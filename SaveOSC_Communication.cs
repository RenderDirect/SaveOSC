using Rug.Osc;
using System.Threading;
using System.Net;
using SaveOSC.SQL_Integration;


namespace SaveOSC_Communication { 
    public class OSC_Communication
    {
        public OscReceiver saveOSC_Receiver;
        private OscSender saveOSC_Sender;
        private Thread threadRun;
        public event Action<string, object> receivedParameters;
        public event Action reloadAction;
         
        

        //Blacklists unwanted values from being passthrough
        string[] blacklist = { "SyncData", "SyncIndex", "current_tracking", "FT", "Velocity", "Angular", "Go/", "Grounded", "Upright", "Viseme", "Voice" };
    
    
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
                
                //Filter OscPacket to OscMessage 
                if (packet is OscMessage message)
                {
                    bool blacklisted = false;
                    foreach (string item in blacklist)
                    {
                        if (message.Address.Contains(item)) { 
                        //Verifies blacklist and if found, sets true
                        blacklisted = true;
                        break;
                        }
                    }


                    if (!blacklisted) {
                        //Detects if an avatar switch happened || Condition for updating values with saved ones
                        if (message.Address == "/avatar/change")
                        {
                            //Detects if an Avatar change or Reset occured
                            Console.Clear();
                            Console.WriteLine("Avatar Changed");

                            Task.Run(async () =>
                            {
                                await Task.Delay(1500); //1.5 second delay in order to Allow Avatar animator to load
                                reloadAction?.Invoke();
                            });
                        }
                        //Passes String Address and Object Count/Value
                        receivedParameters?.Invoke(message.Address, message.Count > 0 ? message[0] : "No Value");
                    }
                }
            }
        }

        public void SendOscMessage(string addressing, object values)
        {

            //Conversion of Long and Doubles for VRChat. Notice: Might change/remove soon since VRChat will make updates regarding this subject.
            object valueConversion = values switch
            {

                long longToInt => (int)longToInt, 
                double doubleToFloat => (float)doubleToFloat,
                _ => values
            };
            
            //Passes address and convertedValue to be sent through OSC.
            Console.WriteLine($"SendOscMessage: {addressing} {valueConversion}");
            OscMessage message = new(addressing, valueConversion);
            saveOSC_Sender.Send(message);
        }

       
    }
}