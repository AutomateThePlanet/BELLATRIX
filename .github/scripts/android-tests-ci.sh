#!/usr/bin/env bash
# Runs inside reactivecircus/android-emulator-runner (the emulator is booted): starts Appium on 127.0.0.1:4723, waits for
# it, then runs the CI-tagged Android tests of tests/Bellatrix.Mobile.Android.Tests selected by ANDROID_CI_TEST_FILTER.
# Afterwards it fails when the number of sessions Appium created differs from the number it deleted (a driver that was not quit,
# or quit twice: issue #63). Used by .github/workflows/github-actions-tests-android.yml.
set -euo pipefail

out="artifacts/android-tests"
mkdir -p "$out" artifacts/test-results

adb devices
adb shell getprop ro.build.version.release

# A cold-booted emulator can show an "<app> isn't responding" dialog on top of everything. Give the system a moment, then tap
# "Wait" until no such dialog is left (best effort: it never fails the script). uiautomator dump works here because the
# uiautomator2 server is not running yet.
dismiss_anr_dialogs() {
  local xml bounds x1 y1 x2 y2
  for _ in 1 2 3 4 5 6; do
    adb shell uiautomator dump /sdcard/window.xml > /dev/null 2>&1 || return 0
    xml="$(adb shell cat /sdcard/window.xml 2>/dev/null || true)"
    bounds="$(printf '%s' "$xml" | grep -o 'resource-id="android:id/aerr_wait"[^>]*bounds="\[[0-9]*,[0-9]*\]\[[0-9]*,[0-9]*\]"' | grep -o '\[[0-9]*,[0-9]*\]\[[0-9]*,[0-9]*\]' | head -n 1 || true)"
    [ -z "$bounds" ] && return 0
    x1="$(echo "$bounds" | sed -E 's/\[([0-9]+),([0-9]+)\]\[([0-9]+),([0-9]+)\]/\1/')"
    y1="$(echo "$bounds" | sed -E 's/\[([0-9]+),([0-9]+)\]\[([0-9]+),([0-9]+)\]/\2/')"
    x2="$(echo "$bounds" | sed -E 's/\[([0-9]+),([0-9]+)\]\[([0-9]+),([0-9]+)\]/\3/')"
    y2="$(echo "$bounds" | sed -E 's/\[([0-9]+),([0-9]+)\]\[([0-9]+),([0-9]+)\]/\4/')"
    echo "Dismissing an application-not-responding dialog (Wait at $(( (x1 + x2) / 2 )),$(( (y1 + y2) / 2 )))"
    adb shell input tap "$(( (x1 + x2) / 2 ))" "$(( (y1 + y2) / 2 ))" || true
    sleep 5
  done
  return 0
}
sleep 20
dismiss_anr_dialogs

# ApiDemos of the Bellatrix.Mobile.DemoApps package targets an old SDK: Android 14 puts a "This app was built for an older version
# of Android" dialog (DeprecatedTargetSdkVersionDialog) over it at every launch, and the tests then find no element. Dismiss it
# (focus the OK button with the d-pad, press it) for as long as the script runs. Only adb input is used, so the uiautomator2
# session is not disturbed.
#
# The key presses can leave the focus on the first EditText of the page behind the dialog, and the soft keyboard comes up. It then
# covers the lower part of the screen (the labels of ApiDemos' Controls1 are below it), so a lookup that has to scroll cannot find
# them (issue #115). So after a dismissal the loop closes a keyboard that came up (BACK only hides it while it is shown).
dismiss_deprecated_sdk_dialog_loop() {
  while true; do
    if adb shell dumpsys window 2>/dev/null | grep -q 'mCurrentFocus=.*DeprecatedTargetSdkVersionDialog'; then
      echo "$(date +%T) dismissing the deprecated target SDK dialog" >> "$out/dialog.log"
      adb shell input keyevent KEYCODE_DPAD_DOWN
      adb shell input keyevent KEYCODE_ENTER
      for _ in 1 2 3; do
        sleep 1
        if adb shell dumpsys input_method 2>/dev/null | grep -q 'mInputShown=true'; then
          echo "$(date +%T) the soft keyboard came up after the dismissal, hiding it" >> "$out/dialog.log"
          adb shell input keyevent KEYCODE_BACK
          break
        fi
      done
    fi
    sleep 1
  done
}
# Ask the system not to show the dialog at all (a debug property the shell may set); the loop stays as the fallback and logs
# every dismissal, so $out/dialog.log shows whether the property worked.
adb shell setprop debug.wm.disable_deprecated_target_sdk_dialog true || true
echo "debug.wm.disable_deprecated_target_sdk_dialog=$(adb shell getprop debug.wm.disable_deprecated_target_sdk_dialog | tr -d '\r')" > "$out/dialog.log"
dismiss_deprecated_sdk_dialog_loop &
dialog_pid=$!

appium --address 127.0.0.1 --port 4723 --log-no-colors --log "$out/appium.log" &
appium_pid=$!
stop_appium() { kill "$appium_pid" "$dialog_pid" 2>/dev/null || true; }
trap stop_appium EXIT

ready=0
for _ in $(seq 1 60); do
  if curl --silent --fail http://127.0.0.1:4723/status > "$out/appium-status.json"; then
    ready=1
    break
  fi
  sleep 2
done
if [ "$ready" -ne 1 ]; then
  echo "Appium did not answer /status within 120 s" >&2
  tail -n 50 "$out/appium.log" >&2 || true
  exit 1
fi
cat "$out/appium-status.json"; echo

# Diagnostics of issue #115 (the page source of the screen the Label tests start on, and which lookups find "textColorPrimary"):
# written to $out (controls1-start.xml, lookup-*.txt, lookup-*-after.xml), uploaded with the results. Best effort: they never fail the job.
set +e
ANDROID_DIAGNOSTICS_DIR="$PWD/$out" dotnet test tests/Bellatrix.Mobile.Android.Tests/Bellatrix.Mobile.Android.Tests.csproj --configuration Debug --no-build \
  --filter "TestCategory=Diagnostic" \
  --logger "trx;LogFileName=android-diagnostics.trx" --logger "console;verbosity=normal" --results-directory artifacts/test-results
echo "Diagnostics exit code: $? (not a failure)"

ANDROID_DIAGNOSTICS_DIR="$PWD/$out" dotnet test tests/Bellatrix.Mobile.Android.Tests/Bellatrix.Mobile.Android.Tests.csproj --configuration Debug --no-build \
  --filter "${ANDROID_CI_TEST_FILTER:?}" \
  --logger "trx;LogFileName=android.trx" --logger "console;verbosity=normal" --results-directory artifacts/test-results
test_exit=$?
set -e

# What the device shows after the tests (uploaded with the results), whatever the outcome.
adb exec-out screencap -p > "$out/screen.png" || true
adb shell dumpsys window 2>/dev/null | grep -E "mCurrentFocus|mFocusedApp" > "$out/focus.txt" || true

# Every session that was created is deleted (quit) exactly once: fewer deletes mean a driver that was never quit, more mean one
# that was quit twice (issue #63).
grep -E '<-- DELETE /session/' "$out/appium.log" > "$out/session-deletes.txt" || true
created="$(grep -c -E '<-- POST /session 200' "$out/appium.log" || true)"
deleted="$(grep -c -E '<-- DELETE /session/[^ ]+ 200' "$out/session-deletes.txt" || true)"
all_deletes="$(wc -l < "$out/session-deletes.txt")"
echo "Sessions created: $created, deleted: $deleted, delete requests: $all_deletes"
if [ "$created" -ne "$deleted" ] || [ "$deleted" -ne "$all_deletes" ]; then
  echo "Not every session was quit exactly once (see $out/session-deletes.txt)." >&2
  [ "$test_exit" -eq 0 ] && test_exit=1
fi
exit "$test_exit"
