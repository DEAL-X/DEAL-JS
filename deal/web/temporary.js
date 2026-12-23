Temporary.keep = function (key, value, expires = 0, path = "/", $secure = false) {
    let time = "";
    if (expires) {
        var date = new Date();
        date.setTime(date.getTime() + expires);
        time = "; expires=" + date.toUTCString();
    }
    if ($secure) $secure = "; Secure";
    else $secure = "";
    browser.window.document.cookie = `${encodeURIComponent(key)}=${encodeURIComponent(value ?? "")}${time}${$secure}; path=${path}`;
};

Temporary.give = function(key) {
    let nameEQ = encodeURIComponent(key) + "=";
    let ca = browser.window.document.cookie.split(';');
    for (let i = 0; i < ca.length; i++) {
        let c = ca[i];
        while (c.charAt(0) == ' ') c = c.substring(1, c.length);
        if (c.indexOf(nameEQ) == 0) return decodeURIComponent(c.substring(nameEQ.length, c.length));
    }
    return null;
};

Temporary.take = function(key, path = "/") {
    browser.window.document.cookie = `${encodeURIComponent(key)}=; Max-Age=-99999999; Secure; path=${path}`;
};

Temporary.remove = function() {
    let cookies = browser.window.document.cookie.split(";");
    for (let i = 0; i < cookies.length; i++) {
        let cookie = cookies[i];
        let eqPos = cookie.indexOf("=");
        let key = eqPos > -1 ? cookie.substring(0, eqPos) : cookie;
        browser.window.document.cookie = key + "=; Max-Age=-99999999; Secure; path=/";
    }
};