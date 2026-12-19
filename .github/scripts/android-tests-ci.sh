#!/usr/bin/env bash
# Runs inside reactivecircus/android-emulator-runner (the emulator is booted): starts Appium on 127.0.0.1:4723, waits for
# it, then runs the CI-tagged Android tests of tests/Bellatrix.Mobile.Android.Tests selected by ANDROID_CI_TEST_FILTER.
# Afterwards it fails when the Appium log shows a session that was deleted (quit) and answered with an error, i.e. a
# driver that was quit twice (issue #63). Used by .github/workflows/github-actions-tests-android.yml.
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

appium --address 127.0.0.1 --port 4723 --log-no-colors --log "$out/appium.log" &
appium_pid=$!
stop_appium() { kill "$appium_pid" 2>/dev/null || true; }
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

set +e
dotnet test tests/Bellatrix.Mobile.Android.Tests/Bellatrix.Mobile.Android.Tests.csproj --configuration Debug --no-build \
  --filter "${ANDROID_CI_TEST_FILTER:?}" \
  --logger "trx;LogFileName=android.trx" --logger "console;verbosity=normal" --results-directory artifacts/test-results
test_exit=$?
set -e

# What the device shows after the tests (uploaded with the results), whatever the outcome.
adb exec-out screencap -p > "$out/screen.png" || true
adb shell dumpsys window 2>/dev/null | grep -E "mCurrentFocus|mFocusedApp" > "$out/focus.txt" || true

# Every session is quit once: a DELETE of a session that Appium answers with an error is a second quit of the same driver.
grep -E '<-- DELETE /session/' "$out/appium.log" > "$out/session-deletes.txt" || true
echo "Session deletes: $(wc -l < "$out/session-deletes.txt")"
cat "$out/session-deletes.txt"
failed_deletes="$(grep -E '<-- DELETE /session/[^ ]+ [45][0-9][0-9]' "$out/session-deletes.txt" || true)"
if [ -n "$failed_deletes" ]; then
  echo "A driver was quit twice (the session delete below failed):" >&2
  echo "$failed_deletes" >&2
  [ "$test_exit" -eq 0 ] && test_exit=1
fi
exit "$test_exit"
