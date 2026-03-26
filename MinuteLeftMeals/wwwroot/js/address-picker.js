(function () {
    function $(sel) { return document.querySelector(sel); }
    function show(id, visible) { var e = document.getElementById(id); if (e) e.style.display = visible ? '' : 'none'; }
    function setIfEmpty(input, value) { if (input && !input.value) input.value = value; }
    function getAntiForgery(){
        var form = document.getElementById('af-token');
        if (!form) return null;
        var input = form.querySelector('input[name="__RequestVerificationToken"]');
        return input ? input.value : null;
    }
    function findInput(field){
        // Try by id, then by exact name, then by name suffix (handles prefixes)
        var el = document.getElementById(field);
        if (el) return el;
        var byName = document.getElementsByName(field);
        if (byName && byName[0]) return byName[0];
        var suff = document.querySelector('[name$=".' + field + '"]');
        if (suff) return suff;
        return null;
    }
    function persist(lat, lon){
        var holder = document.getElementById('geo-save-url');
        if (!holder) return;
        var url = holder.getAttribute('data-url');
        var token = getAntiForgery();
        if (!url || !token) return;
        try {
            fetch(url, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8',
                    'RequestVerificationToken': token
                },
                body: '__RequestVerificationToken=' + encodeURIComponent(token) + '&lat=' + encodeURIComponent(lat) + '&lon=' + encodeURIComponent(lon),
                credentials: 'same-origin'
            }).catch(function(){});
        } catch(e) {}
    }
    function setInputs(latVal, lonVal){
        var lat = findInput('Latitude');
        var lon = findInput('Longitude');
        if (lat && lon) {
            lat.value = Number(latVal).toFixed(6);
            lon.value = Number(lonVal).toFixed(6);
            try { lat.dispatchEvent(new Event('input')); lon.dispatchEvent(new Event('input')); } catch(e) {}
        }
    }
    function getStored(){
        try{
            var la = parseFloat(localStorage.getItem('mlm_lat'));
            var lo = parseFloat(localStorage.getItem('mlm_lon'));
            if (isFinite(la) && isFinite(lo)) return { lat: la, lon: lo };
        }catch(e){}
        return null;
    }

    // Only auto-detect mode is supported. Ensure its section is visible.
    show('autoSection', true);

    var btnDetect = $('#btnDetectLocation');
    function detect() {
        if (!navigator.geolocation) return;
        navigator.geolocation.getCurrentPosition(function (pos) {
            setInputs(pos.coords.latitude, pos.coords.longitude);
            try { localStorage.setItem('mlm_lat', String(pos.coords.latitude)); localStorage.setItem('mlm_lon', String(pos.coords.longitude)); } catch(e){}
            // Persist to server if authenticated
            try { persist(pos.coords.latitude.toFixed(6), pos.coords.longitude.toFixed(6)); } catch(e) {}
        }, function (err) {
            console.warn('Geolocation failed', err);
            var stored = getStored();
            if (stored) { setInputs(stored.lat, stored.lon); }
        }, { enableHighAccuracy: true, timeout: 8000 });
    }
    if (btnDetect) { btnDetect.addEventListener('click', detect); }

    // Attempt detection automatically on load for convenience
    // If we already have stored coordinates (e.g., from home page), prefill immediately
    var s = getStored();
    if (s) { setInputs(s.lat, s.lon); }
    detect();

})();


