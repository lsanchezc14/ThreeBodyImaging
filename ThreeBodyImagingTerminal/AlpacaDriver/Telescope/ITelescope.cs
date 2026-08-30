using ASCOM.Alpaca.Discovery;

namespace ThreeBodyImagingTerminal.AlpacaDriver.Telescope
{
    public interface ITelescope
    {
        public Task DiscoverDeviceAsync();
        public void ConnectDeviceAsync(AscomDevice device);
        public void ConnectCameraAsync(AscomDevice device);
        public TelescopeTelemetry GetTelescopeTelemetry();
        public Task FindHomeAsync();
        public Task SlewToAltAzTaskAsync(double azimuth, double altitude);
    }
}