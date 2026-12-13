using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Devices.Sensors;
using Microsoft.Maui.Maps;

namespace PM2E330148;

public partial class MainPage : ContentPage
{
    public class Sucursal
    {
        public string Nombre { get; set; } = string.Empty;
        public Location Ubicacion { get; set; } = new Location();
    }

    private readonly List<Sucursal> _sucursales;
    private readonly Location _ubicacionJuticalpa = new(14.6667, -86.2167);
    private Location? _ultimaUbicacionUsuario;
    private Pin? _pinUsuario;

    public MainPage()
    {
        InitializeComponent();

        _sucursales = new List<Sucursal>
        {
            new Sucursal { Nombre = "Tegucigalpa", Ubicacion = new Location(14.0723, -87.1921) },
            new Sucursal { Nombre = "Juticalpa", Ubicacion = new Location(14.6667, -86.2167) },
            new Sucursal { Nombre = "Catacamas", Ubicacion = new Location(14.8333, -85.8833) }
        };

        InicializarMapa();
    }

    private void InicializarMapa()
    {
        mapa.Pins.Clear();

        foreach (var sucursal in _sucursales)
        {
            mapa.Pins.Add(new Pin
            {
                Label = sucursal.Nombre,
                Address = $"Sucursal {sucursal.Nombre}",
                Location = sucursal.Ubicacion,
                Type = PinType.Place
            });
        }

        mapa.MoveToRegion(MapSpan.FromCenterAndRadius(_ubicacionJuticalpa, Distance.FromKilometers(80)));
        lblEstado.Text = "Mapa centrado en Juticalpa (80 km)";
    }

    private async void OnMiUbicacionClicked(object sender, EventArgs e)
    {
        await ObtenerUbicacionActualAsync();
    }

    private async void OnSucursalMasCercanaClicked(object sender, EventArgs e)
    {
        var ubicacion = await ObtenerUbicacionActualAsync();
        if (ubicacion == null)
            return;

        Sucursal? masCercana = null;
        double menorDistanciaKm = double.MaxValue;

        foreach (var sucursal in _sucursales)
        {
            double distanciaKm = Location.CalculateDistance(ubicacion, sucursal.Ubicacion, DistanceUnits.Kilometers);
            if (distanciaKm < menorDistanciaKm)
            {
                menorDistanciaKm = distanciaKm;
                masCercana = sucursal;
            }
        }

        if (masCercana != null)
        {
            lblDistancia.Text = $"Más cercana: {masCercana.Nombre} a {menorDistanciaKm:0.0} km";
            ActualizarCobertura(menorDistanciaKm);
        }
    }

    private void OnAcercarClicked(object sender, EventArgs e)
    {
        AplicarZoom(1.0);
    }

    private void OnAlejarClicked(object sender, EventArgs e)
    {
        AplicarZoom(10.0);
    }

    private void AplicarZoom(double radioKm)
    {
        var centro = _ultimaUbicacionUsuario ?? _ubicacionJuticalpa;
        mapa.MoveToRegion(MapSpan.FromCenterAndRadius(centro, Distance.FromKilometers(radioKm)));
        lblEstado.Text = $"Zoom aplicado: {radioKm:0.#} km (Lat: {centro.Latitude:0.0000}, Lon: {centro.Longitude:0.0000})";
    }

    private async Task<Location?> ObtenerUbicacionActualAsync()
    {
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            }

            if (status != PermissionStatus.Granted)
            {
                lblEstado.Text = "Permiso negado";
                return null;
            }

            var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10));
            var location = await Geolocation.Default.GetLocationAsync(request);

            if (location == null)
            {
                lblEstado.Text = "Ubicación null";
                return null;
            }

            _ultimaUbicacionUsuario = location;

            if (_pinUsuario != null)
            {
                mapa.Pins.Remove(_pinUsuario);
            }

            _pinUsuario = new Pin
            {
                Label = "Estoy aquí",
                Address = $"{location.Latitude:0.0000}, {location.Longitude:0.0000}",
                Location = location,
                Type = PinType.Generic
            };

            mapa.Pins.Add(_pinUsuario);
            mapa.MoveToRegion(MapSpan.FromCenterAndRadius(location, Distance.FromKilometers(1)));

            lblEstado.Text = $"Lat: {location.Latitude:0.0000}, Lon: {location.Longitude:0.0000}";
            return location;
        }
        catch (FeatureNotEnabledException)
        {
            lblEstado.Text = "GPS apagado";
            return null;
        }
        catch (FeatureNotSupportedException)
        {
            lblEstado.Text = "Equipo sin GPS";
            return null;
        }
        catch (PermissionException)
        {
            lblEstado.Text = "Permiso negado";
            return null;
        }
        catch (Exception ex)
        {
            lblEstado.Text = $"Error al leer GPS: {ex.Message}";
            return null;
        }
    }

    private void ActualizarCobertura(double distanciaKm)
    {
        if (distanciaKm <= 25)
        {
            lblCobertura.Text = "Entrega gratis";
            lblCobertura.BackgroundColor = Color.FromArgb("#DCFCE7");
        }
        else if (distanciaKm <= 100)
        {
            lblCobertura.Text = "Entrega con costo";
            lblCobertura.BackgroundColor = Color.FromArgb("#FEF3C7");
        }
        else
        {
            lblCobertura.Text = "Fuera de cobertura";
            lblCobertura.BackgroundColor = Color.FromArgb("#FEE2E2");
        }
    }
}

/*
Respuesta a la pregunta:
¿Por qué la distancia de la app no es lo que recorrería un repartidor por la carretera?
Por la simple razon de que la app solo calcula la distancia en linea recta entre los dos puntos
mientras que en la realidad hay curvas y no es recto tomaria muchos mas kilometros solo por esas curvas,
entonces ir en linea recta solo es un aproximado a la distancia real que recorreria el repartidor.
*/