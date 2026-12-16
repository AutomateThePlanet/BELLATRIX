// DEPTH 3: outerHost > middleHost > innerHost, each level is an open shadow root.
const outerRoot = document.querySelector("#outerHost").attachShadow({ mode: "open" });
outerRoot.innerHTML = '<span id="level1Label" class="level">Level 1</span><a id="outerLink" href="#top">Outer link</a><input name="outerInput"><div id="middleHost"></div>';

const middleRoot = outerRoot.querySelector("#middleHost").attachShadow({ mode: "open" });
middleRoot.innerHTML =
    '<span id="level2Label" class="level">Level 2</span>' +
    '<ul><li class="item">One</li><li class="item">Two</li><li class="item">Three</li></ul>' +
    '<div id="innerHost"></div>';

const innerRoot = middleRoot.querySelector("#innerHost").attachShadow({ mode: "open" });
innerRoot.innerHTML = '<span id="level3Label" class="level">Level 3</span><button id="deepButton">Deep button</button>';

// SLOT: the button above (light DOM of slotHost) is rendered inside the shadow root through the slot.
const slotRoot = document.querySelector("#slotHost").attachShadow({ mode: "open" });
slotRoot.innerHTML = '<div class="wrapper"><span id="slotLabel">Slot wrapper</span><slot></slot></div>';

// CLOSED ROOT: host.shadowRoot is null for page script, a driver can still reach it.
const closedRoot = document.querySelector("#closedHost").attachShadow({ mode: "closed" });
closedRoot.innerHTML = '<button id="closedButton">Closed button</button>';
