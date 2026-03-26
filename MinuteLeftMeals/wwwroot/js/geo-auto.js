(function(){
  function redirectTo(url, lat, lon){
    if(!url || lat==null || lon==null) return;
    var u = new URL(url, window.location.origin);
    u.searchParams.set('lat', String(lat));
    u.searchParams.set('lon', String(lon));
    window.location.replace(u.toString());
  }
  function store(lat, lon){
    try{
      localStorage.setItem('mlm_lat', String(lat));
      localStorage.setItem('mlm_lon', String(lon));
    }catch(e){}
  }
  function existing(){
    try{
      var lat = parseFloat(localStorage.getItem('mlm_lat'));
      var lon = parseFloat(localStorage.getItem('mlm_lon'));
      if(!isFinite(lat) || !isFinite(lon)) return null;
      return {lat: lat, lon: lon};
    }catch(e){ return null; }
  }

  function getAntiForgery(){
    var form = document.getElementById('af-token');
    if (!form) return null;
    var input = form.querySelector('input[name="__RequestVerificationToken"]');
    return input ? input.value : null;
  }
  function tryPersist(lat, lon){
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
        body: '__RequestVerificationToken=' + encodeURIComponent(token) +
              '&lat=' + encodeURIComponent(lat) +
              '&lon=' + encodeURIComponent(lon),
        credentials: 'same-origin'
      }).catch(function(){});
    } catch(e) {}
  }

  var target = document.getElementById('geo-redirect-to');
  var targetUrl = target ? target.getAttribute('data-url') : null;

  function onPosition(pos){
    var lat = +(pos.coords.latitude.toFixed(6));
    var lon = +(pos.coords.longitude.toFixed(6));
    store(lat, lon);
    tryPersist(lat, lon);
    if (targetUrl){ redirectTo(targetUrl, lat, lon); }
  }
  function onError(err){
    // If we already have a stored location, optionally redirect using it
    var ex = existing();
    if (ex){ tryPersist(ex.lat, ex.lon); }
    if (ex && targetUrl){ redirectTo(targetUrl, ex.lat, ex.lon); }
    // Otherwise, do nothing; user can proceed without location
  }

  if (navigator.geolocation){
    navigator.geolocation.getCurrentPosition(onPosition, onError, { enableHighAccuracy: true, timeout: 8000 });
  } else {
    var ex = existing();
    if (ex){ tryPersist(ex.lat, ex.lon); }
    if (ex && targetUrl){ redirectTo(targetUrl, ex.lat, ex.lon); }
  }
})();
