using Rug.Osc;
using System.Threading;
using System.Net;
using SQLite_Connection;

namespace SaveOSC_Communication { 
    public class OSC_Communication
    {
        SQLite_Integration OSC_SQLPassing = new();
        private OscReceiver saveOSC_Receiver;
        private OscSender saveOSC_Sender;
        private Thread threadRun;
    
        //Blacklists unwanted values from being passthrough
        string[] blacklist = { "VF", "Velocity", "Angular", "Go/", "Grounded", "Voice", "Upright", "Viseme" };
    
    
        public OSC_Communication()
        {
            VRC_IO();
    
            threadRun = new Thread(ListenLoop) { IsBackground = true };
            threadRun.Start();
        }
    
        private void VRC_IO()
        {
            //Establishes receiving and sending port connections for Vrchat by default
            saveOSC_Receiver = new OscReceiver(9001);
            saveOSC_Receiver.Connect();
    
            saveOSC_Sender = new OscSender(IPAddress.Loopback, 0, 9000);
            saveOSC_Sender.Connect();
        }
    
    
        public void ListenLoop()
        {
            //Listens to OSC receiver constantly and passes data to SQLite DB after filtering through blacklist
            while (saveOSC_Receiver.State == OscSocketState.Connected)
            {
                OscPacket packet = saveOSC_Receiver.Receive();
    
                if (packet is OscMessage message && !blacklist.Any(item => message.Address.Contains(item)))
                {
                    if (message.Address.Contains("avatar/change"))
                    {
                        OSC_SQLPassing.ClearDB();
                    }
                    OSC_SQLPassing.OscToSQL_PassData(message.Address, message.Count > 0 ? message[0] : "No Value");
                    //Console.WriteLine($"VRChat_OSC - {message.Address}: {message.Count > 0 ? message[0] : "No Value"}");
    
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