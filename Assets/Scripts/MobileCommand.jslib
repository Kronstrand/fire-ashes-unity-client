mergeInto(LibraryManager.library, {
    InstallCommandField: function (receiver) {
        // Touch support alone also matches desktop PCs and laptops.
        var mobile = /Android|iPhone|iPad|iPod/i.test(navigator.userAgent);
        // iPadOS can request desktop sites and identify itself as a Mac.
        var desktopModeIPad = (navigator.platform === 'MacIntel' || /Macintosh/i.test(navigator.userAgent)) && navigator.maxTouchPoints > 1;
        if (!mobile && !desktopModeIPad) return 0;
        var target = UTF8ToString(receiver);
        var canvas = Module.canvas;
        var form = document.createElement('form');
        var input = document.createElement('input');
        var send = document.createElement('button');
        form.style.cssText = 'position:fixed;z-index:2147483647;display:none;margin:0;padding:0;box-sizing:border-box;background:#151515;opacity:0';
        input.style.cssText = 'flex:1;min-width:0;font:16px sans-serif;color:white;background:#151515;border:0;padding:6px';
        input.setAttribute('aria-label', 'Game command');
        input.setAttribute('enterkeyhint', 'send');
        input.setAttribute('autocapitalize', 'off');
        input.setAttribute('autocorrect', 'off');
        input.autocomplete = 'off';
        input.spellcheck = false;
        send.type = 'submit';
        send.textContent = 'Send';
        send.style.cssText = 'display:none;background:#242424;color:#f3ce8c;border:0;font:16px sans-serif;padding:0 12px';
        form.appendChild(input);
        form.appendChild(send);
        document.body.appendChild(form);

        // Unity hides its footer on mobile. Keep its button reachable even
        // when the game is embedded in a frame smaller than the iPad screen.
        var ipad = desktopModeIPad || /iPad/i.test(navigator.userAgent);
        var button = ipad && document.getElementById('unity-fullscreen-button');
        var container = canvas.parentNode;
        var request = container.requestFullscreen || container.webkitRequestFullscreen;
        var restoreButton;
        var useGameKeyboard = false;
        function syncFullscreen() {
            var root = document.fullscreenElement || document.webkitFullscreenElement;
            container.classList.toggle('ipad-fullscreen', root === container);
            var active = root === container || root === canvas;
            if (active !== useGameKeyboard) {
                useGameKeyboard = active;
                if (active) input.blur();
                SendMessage(target, active ? 'EnableIPadKeyboard' : 'DisableIPadKeyboard');
            }
            layout();
        }
        if (button && request) {
            var footer = button.parentNode;
            var next = button.nextSibling;
            var style = document.createElement('style');
            style.textContent =
                'body > #unity-fullscreen-button { position:fixed; right:4px; bottom:4px; z-index:2147483646 }' +
                '#unity-container.ipad-fullscreen { transform:none!important; inset:0!important; width:100%!important; height:100%!important }' +
                '.ipad-fullscreen #unity-canvas { display:block; width:100%!important; height:100%!important }' +
                '.ipad-fullscreen #unity-footer { display:none }';
            document.head.appendChild(style);
            document.body.appendChild(button);
            var enterFullscreen = function (event) {
                event.stopImmediatePropagation();
                event.preventDefault();
                // Safari requires the request inside the tap, before Unity's next frame.
                var result = request.call(container);
                if (result && result.catch) result.catch(function (error) {
                    console.warn('iPad fullscreen request failed', error);
                });
            };
            button.addEventListener('click', enterFullscreen, true);
            restoreButton = function () {
                button.removeEventListener('click', enterFullscreen, true);
                container.classList.remove('ipad-fullscreen');
                footer.insertBefore(button, next);
                style.remove();
            };
        }

        // A real input receives the original tap, including on iOS. Move it
        // above the keyboard while editing, leaving Unity to draw it at rest.
        var editing = false;
        var viewport = window.visualViewport;
        var initialHeight = 0;
        var keyboardVisible = false;
        function viewportHeight() {
            return viewport ? viewport.height : window.innerHeight;
        }
        // Android's Back button can dismiss the keyboard without blurring the input.
        function resize() {
            if (editing) {
                var shrink = initialHeight - viewportHeight();
                if (shrink > 100) keyboardVisible = true;
                if (keyboardVisible && shrink < 60) input.blur();
            }
            layout();
        }
        function layout() {
            if (useGameKeyboard) {
                form.style.display = 'none';
                return;
            }
            var box = canvas.getBoundingClientRect();
            var b = form.bounds;
            if (!b) return;
            form.style.display = 'flex';
            form.style.left = box.left + box.width * b.x + 'px';
            form.style.top = (editing ? Math.max(viewport ? viewport.offsetTop : 0, box.top) : box.top + box.height * b.y) + 'px';
            form.style.width = box.width * b.w + 'px';
            form.style.height = (editing ? 44 : box.height * b.h) + 'px';
            form.style.opacity = editing ? '1' : '0';
            send.style.display = editing ? 'block' : 'none';
        }
        input.onfocus = function () {
            initialHeight = viewportHeight();
            keyboardVisible = false;
            editing = true;
            layout();
        };
        // Safari needs focus inside the actual user gesture. Hit-test against
        // the live canvas rectangle even if its CSS position has changed.
        function touchEnd(event) {
            if (useGameKeyboard) return;
            if (editing) {
                if (event.target === canvas) input.blur();
                return;
            }
            if (/Android/i.test(navigator.userAgent) || !form.bounds || event.changedTouches.length !== 1) return;
            if (event.target !== canvas && event.target !== input && event.target !== form) return;
            var touch = event.changedTouches[0];
            var box = canvas.getBoundingClientRect();
            var b = form.bounds;
            var x = (touch.clientX - box.left) / box.width;
            var y = (touch.clientY - box.top) / box.height;
            if (x < b.x || x > b.x + b.w || y < b.y || y > b.y + b.h) return;
            if (event.cancelable) event.preventDefault();
            form.style.opacity = '1';
            input.focus();
        }
        input.onblur = function () {
            editing = false;
            layout();
            SendMessage(target, 'SaveBrowserDraft', input.value);
        };
        send.onmousedown = function (event) { event.preventDefault(); };
        form.onsubmit = function (event) {
            event.preventDefault();
            input.blur();
            SendMessage(target, 'SubmitBrowserCommand');
        };
        document.addEventListener('touchend', touchEnd, { capture: true, passive: false });
        if (viewport) {
            viewport.addEventListener('resize', resize);
            viewport.addEventListener('scroll', layout);
        }
        window.addEventListener('resize', resize);
        window.addEventListener('scroll', layout, true);
        Module.commandField = { form: form, input: input, layout: layout, resize: resize,
            touchEnd: touchEnd, restoreButton: restoreButton, syncFullscreen: syncFullscreen };
        if (ipad) {
            document.addEventListener('fullscreenchange', syncFullscreen);
            document.addEventListener('webkitfullscreenchange', syncFullscreen);
            syncFullscreen();
        }
        return 1;
    },
    PositionCommandField: function (x, y, w, h) {
        var field = Module.commandField;
        field.form.bounds = { x: x, y: y, w: w, h: h };
        field.layout();
    },
    SetCommandDraft: function (value) {
        Module.commandField.input.value = UTF8ToString(value);
    },
    RemoveCommandField: function () {
        var field = Module.commandField;
        if (field.restoreButton) field.restoreButton();
        document.removeEventListener('fullscreenchange', field.syncFullscreen);
        document.removeEventListener('webkitfullscreenchange', field.syncFullscreen);
        document.removeEventListener('touchend', field.touchEnd, true);
        if (window.visualViewport) {
            window.visualViewport.removeEventListener('resize', field.resize);
            window.visualViewport.removeEventListener('scroll', field.layout);
        }
        window.removeEventListener('resize', field.resize);
        window.removeEventListener('scroll', field.layout, true);
        field.form.remove();
        delete Module.commandField;
    }
});
