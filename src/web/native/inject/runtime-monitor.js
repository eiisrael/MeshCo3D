(function () {
    "use strict";

    if (window.__bp3dRuntimeMonitorInstalled) return;
    window.__bp3dRuntimeMonitorInstalled = true;

    function text(value, limit) {
        try {
            return String(value == null ? "" : value).slice(0, limit || 300);
        } catch (_) {
            return "";
        }
    }

    function report(eventName, errorName, message, line, column) {
        try {
            if (!window.chrome || !window.chrome.webview ||
                typeof window.chrome.webview.postMessage !== "function") {
                return;
            }

            window.chrome.webview.postMessage({
                type: "runtime-log",
                event: text(eventName, 64),
                name: text(errorName, 80),
                message: text(message, 300),
                origin: text(window.location && window.location.origin, 160),
                line: Number(line) || 0,
                column: Number(column) || 0
            });
        } catch (_) {
            // Telemetry must never interfere with page execution.
        }
    }

    window.addEventListener("error", function (event) {
        var error = event && event.error;
        report(
            "window.error",
            error && error.name ? error.name : "JavaScriptError",
            event && event.message ? event.message : "Script/resource error",
            event && event.lineno,
            event && event.colno
        );
    }, true);

    window.addEventListener("unhandledrejection", function (event) {
        var reason = event && event.reason;
        report(
            "unhandledrejection",
            reason && reason.name ? reason.name : "UnhandledRejection",
            reason && reason.message ? reason.message : text(reason, 300),
            0,
            0
        );
    });

    report("runtime.ready", "Telemetry", "monitor installed", 0, 0);
})();
