window.onscroll = function (ev) {
    var docHeight = document.body.offsetHeight;
    docHeight = docHeight == undefined ? window.document.documentElement.scrollHeight : docHeight;

    var winheight = window.innerHeight;
    winheight = winheight == undefined ? document.documentElement.clientHeight : winheight;

    var scrollpoint = window.scrollY;
    scrollpoint = scrollpoint == undefined ? window.document.documentElement.scrollTop : scrollpoint;

    if ((scrollpoint + winheight) >= docHeight) {
        document.getElementById("myURL12").style.color = "red";
    }
};

document.getElementById("myEmail11").addEventListener("input", function (ev) {
    document.getElementById("myEmail11InputEventValue").textContent = ev.target.value;
});
