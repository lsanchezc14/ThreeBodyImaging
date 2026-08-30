using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ASCOM.Alpaca.Clients;
using ASCOM.Alpaca.Discovery;

namespace ThreeBodyImagingTerminal.AlpacaDriver.Telescope
{
    public class ThreeImagingTelescope : ITelescope
    {
        private List<AscomDevice> _devices = new List<AscomDevice>();
        private AlpacaTelescope? _telescope;
        private AlpacaCamera? _camera;

        public IReadOnlyList<AscomDevice> DiscoveredDevices => _devices;
        public bool IsTelescopeConnected => _telescope?.Connected == true;
        public bool CanFindHome => _telescope?.Connected == true && _telescope.CanFindHome;
        public bool CanSlewToAltAz => _telescope?.Connected == true && _telescope.CanSlewAltAzAsync;
        public AlpacaCamera? AlpacaCamera => _camera;

        public TelescopeTelemetry GetTelescopeTelemetry()
        {
            if (_telescope?.Connected != true)
            {
                throw new InvalidOperationException("The telescope is not connected.");
            }

            return new TelescopeTelemetry(_telescope.Altitude, _telescope.Azimuth, DateTimeOffset.UtcNow);
        }

        public Task FindHomeAsync()
        {
            if (!CanFindHome)
            {
                throw new InvalidOperationException("The connected telescope does not support finding home.");
            }

            return Task.Run(() => _telescope!.FindHome());
        }

        public Task SlewToAltAzTaskAsync(double azimuth, double altitude)
        {
            if (!CanSlewToAltAz)
            {
                throw new InvalidOperationException("The connected telescope does not support altitude/azimuth slewing.");
            }

            if (azimuth is < 0 or > 360)
            {
                throw new ArgumentOutOfRangeException(nameof(azimuth), "Azimuth must be between 0 and 360 degrees.");
            }

            if (altitude is < 0 or > 90)
            {
                throw new ArgumentOutOfRangeException(nameof(altitude), "Altitude must be between 0 and 90 degrees.");
            }

            return Task.Run(() => _telescope!.SlewToAltAzAsync(azimuth, altitude));
        }

        public void ConnectCameraAsync(AscomDevice device)
        {
            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            _camera = AlpacaClient.GetDevice<AlpacaCamera>(device);
            _camera.Connected = true;
        }

        public void ConnectDeviceAsync(AscomDevice device)
        {
            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            _telescope = AlpacaClient.GetDevice<AlpacaTelescope>(device);
            _telescope.Connected = true;
        }

        public async Task DiscoverDeviceAsync()
        {
            var devicesFound = await AlpacaDiscovery.GetAscomDevicesAsync (null);
            _devices = devicesFound.Where(d => !d.IpAddress.Equals("127.0.0.1")).ToList();
        }

    }

    public sealed record TelescopeTelemetry(double Altitude, double Azimuth, DateTimeOffset CapturedAt);
}