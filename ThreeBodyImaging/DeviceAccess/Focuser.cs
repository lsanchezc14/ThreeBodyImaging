using ASCOM.Common.DeviceInterfaces;
using ASCOM.Alpaca.Discovery;
using ASCOM.Alpaca.Clients;
using ASCOM.Common;
using System.Drawing;
using OpenCvSharp;

namespace ThreeBodyImaging.DeviceAccess
{
    public class Focuser : IFocuserV4
    {
        public bool Connecting => throw new NotImplementedException();

        public List<StateValue> DeviceState => throw new NotImplementedException();

        public bool Absolute => throw new NotImplementedException();

        public bool IsMoving => throw new NotImplementedException();

        public int MaxIncrement => throw new NotImplementedException();

        public int MaxStep => throw new NotImplementedException();

        public int Position => throw new NotImplementedException();

        public double StepSize => throw new NotImplementedException();

        public bool TempComp { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

        public bool TempCompAvailable => throw new NotImplementedException();

        public double Temperature => throw new NotImplementedException();

        public bool Connected { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

        public string Description => throw new NotImplementedException();

        public string DriverInfo => throw new NotImplementedException();

        public string DriverVersion => throw new NotImplementedException();

        public short InterfaceVersion => throw new NotImplementedException();

        public string Name => throw new NotImplementedException();

        public IList<string> SupportedActions => throw new NotImplementedException();

        public string Action(string actionName, string actionParameters)
        {
            throw new NotImplementedException();
        }

        public void CommandBlind(string command, bool raw = false)
        {
            throw new NotImplementedException();
        }

        public bool CommandBool(string command, bool raw = false)
        {
            throw new NotImplementedException();
        }

        public string CommandString(string command, bool raw = false)
        {
            throw new NotImplementedException();
        }

        public void Connect()
        {
            throw new NotImplementedException();
        }

        public void Disconnect()
        {
            throw new NotImplementedException();
        }

        public void Dispose()
        {
            throw new NotImplementedException();
        }

        public void Halt()
        {
            throw new NotImplementedException();
        }

        public void Move(int Position)
        {
            throw new NotImplementedException();
        }
    }
}