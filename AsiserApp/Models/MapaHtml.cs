using System.Globalization;
using System.Net;
using AsiserApp.Shared.Servicios;

namespace AsiserApp.Models;

// Mapa liviano con OpenStreetMap y Leaflet: no necesita clave de Google Maps.
// Cada evento es un punto numerado; hoy se usa solo con el cierre del servicio.
public static class MapaHtml
{
    public static string Crear(IReadOnlyList<EventoServicio> eventos)
    {
        var inv = CultureInfo.InvariantCulture;
        var puntos = string.Join(",", eventos.Select((e, i) =>
        {
            var texto = WebUtility.HtmlEncode($"{e.Etapa.Nombre()} · {e.Usuario}") + "<br>" +
                        WebUtility.HtmlEncode($"{e.Fecha.ToLocalTime():d MMM, h:mm tt}");
            return $"[{e.Ubicacion!.Latitud.ToString(inv)},{e.Ubicacion.Longitud.ToString(inv)},\"{(eventos.Count == 1 ? "✓" : (i + 1).ToString())}\",\"{Color(e.Etapa)}\",\"{texto.Replace("\"", "&quot;")}\"]";
        }));

        return $$"""
<!DOCTYPE html><html><head>
<meta name="viewport" content="width=device-width,initial-scale=1,maximum-scale=1">
<link rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css">
<script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"></script>
<style>
html,body,#m{margin:0;height:100%;background:#EEF3F6;font-family:sans-serif}
.p{width:26px;height:26px;border-radius:13px;color:#fff;font:600 13px sans-serif;display:flex;align-items:center;justify-content:center;border:2px solid #fff;box-shadow:0 2px 6px rgba(0,0,0,.35)}
.leaflet-popup-content{font-size:13px;margin:8px 12px}
</style></head><body><div id="m"></div><script>
var d=[{{puntos}}];
var m=L.map('m',{zoomControl:true,attributionControl:true,dragging:true,tap:true});
L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png',{maxZoom:19,attribution:'© OpenStreetMap'}).addTo(m);
var g=[],mk=[];
d.forEach(function(p){
 var i=L.divIcon({className:'',html:'<div class="p" style="background:'+p[3]+'">'+p[2]+'</div>',iconSize:[26,26],iconAnchor:[13,13]});
 mk.push(L.marker([p[0],p[1]],{icon:i}).addTo(m).bindPopup(p[4]));g.push([p[0],p[1]]);
});
if(g.length==1){m.setView(g[0],16);mk[0].openPopup();}else m.fitBounds(g,{padding:[30,30],maxZoom:17});
</script></body></html>
""";
    }

    // Mismo color de cada etapa que en el resto de la app.
    private static string Color(EstadoServicio etapa)
    {
        var c = AsiserApp.Converters.ColoresEstado.Fuerte(etapa);
        return $"#{(int)(c.Red * 255):X2}{(int)(c.Green * 255):X2}{(int)(c.Blue * 255):X2}";
    }
}
