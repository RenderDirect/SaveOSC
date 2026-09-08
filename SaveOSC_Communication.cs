using Rug.Osc;
using System.Threading;
using System.Net;

namespace SaveOSC_Communication { 
    public class OSC_Communication
    {
        public OscReceiver saveOSC_Receiver;
        private OscSender saveOSC_Sender;
        private Thread threadRun;
        public event Action<string, object> receivedParameters;

        //Blacklists unwanted values from being passthrough
        string[] blacklist = { "VF", "Velocity", "Angular", "Go/", "Grounded", "Voice", "Upright", "Viseme" };
    
    
        public OSC_Communication()
        {
            //Standard receiving port for VRChat
            saveOSC_Receiver = new OscReceiver(9001);
            saveOSC_Receiver.Connect();

            //Standard sending port for VRChat
            saveOSC_Sender = new OscSender(IPAddress.Loopback, 0, 9000);
            saveOSC_Sender.Connect();

            
            threadRun = new Thread(ListenLoop) { IsBackground = true };
            threadRun.Start();
        }
    
        private void ListenLoop()
        {
            //Listens to OSC receiver constantly and passes data to SQLite DB after filtering through blacklist
            while (saveOSC_Receiver.State == OscSocketState.Connected)
            {
                OscPacket packet = saveOSC_Receiver.Receive();
    
                if (packet is OscMessage message && !blacklist.Any(item => message.Address.Contains(item)))
                {
                    //Passes String Address and Object Count/Value
                    receivedParameters?.Invoke(message.Address, message.Count > 0 ? message[0] : "No Value");
                }
            }
        }

        public void SendOscMessage(string addressing, object values)
        {
            OscMessage message = new(addressing, values);
            saveOSC_Sender.Send(message);
        }
    }
}