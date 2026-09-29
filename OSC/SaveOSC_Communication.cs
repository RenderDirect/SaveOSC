using BlobHandles;
using BuildSoft.OscCore;
using SaveOSC.SQL_Integration;
using System.Collections.Generic;
using System.Text;



namespace SaveOSC.OSC { 
    public class OSC_Communication
    {
        public OscServer Osc_Receiver;
        private OscClient saveOSC_Sender;
        public event Action<BlobString, OscMessageValues> receivedParameters;
        public event Action reloadAction;
        public static string OscHost = "127.0.0.1";
        public static int sendingPort = 9000;
        public static int receivingPort = 9001;
        private static byte[][] BlacklistParam = new[]
        {
            Encoding.ASCII.GetBytes("SyncDataBool"),
            Encoding.ASCII.GetBytes("SyncDataNum"),
            Encoding.ASCII.GetBytes("SyncIndex"),
            Encoding.ASCII.GetBytes("TC_current_tracking"),
            Encoding.ASCII.GetBytes("Velocity"),
            Encoding.ASCII.GetBytes("Angular"),
            Encoding.ASCII.GetBytes("Grounded"),
            Encoding.ASCII.GetBytes("Voice"),
            Encoding.ASCII.GetBytes("Upright"),
            Encoding.ASCII.GetBytes("Viseme"),
            Encoding.ASCII.GetBytes("FT"),


        };

        public BlobString reloadCondition = new("/avatar/change");
        


        public OSC_Communication()
        {
            //OSC Receiving port
            Osc_Receiver = OscServer.GetOrCreate(receivingPort);

            //OSC Sending Port
            saveOSC_Sender = new OscClient(OscHost, sendingPort);

            //I'm tired boss
            Osc_Feedback();
        }
    
        private void Osc_Feedback()
        {

            Osc_Receiver.AddMonitorCallback((address, value) =>
            {

                ReadOnlySpan<byte> addressBytes = address.Handle.AsSpan();
                
                for(int i = 0;i < BlacklistParam.Length; i++)
                {
                    if (addressBytes.IndexOf(BlacklistParam[i]) >= 0)
                    {
                        return;
                    }
                }
                

                //Detects if an avatar switch happened || Condition for updating values with saved ones
                if (address == reloadCondition)
                {
                    //Detects if an Avatar change or Reset occured
                    Console.Clear();
                    Console.WriteLine("Avatar Changed");
                    
                    Task.Run(async () =>
                    {
                        Console.WriteLine("AsyncTest");
                        await Task.Delay(1500); //1.5 second delay in order to Allow Avatar animator to load
                        //saveOSC_Sender.Send("/avatar/eyeheight", 915);
                        reloadAction?.Invoke();
                    });
                }
                //Passes String Address and Value

                if (value.ElementCount == 0) return; 

                    receivedParameters?.Invoke(address, value);
            });
        }

        public void SendOscMessage(string addressing, object values)
        {
            Console.WriteLine(addressing);
            Console.WriteLine(values);

            switch (values)
            {

                case int i:
                    saveOSC_Sender.Send(addressing, i);
                    Console.WriteLine($"SendOscMessage1: {addressing} {i}"); break;
                case long l:
                    saveOSC_Sender.Send(addressing, (int)l);
                    Console.WriteLine($"SendOscMessage1: {addressing} {l}"); break;

                case float f:
                    saveOSC_Sender.Send(addressing, f);
                    Console.WriteLine($"SendOscMessage2: {addressing} {f}"); break;

                case bool b:
                    saveOSC_Sender.Send(addressing, b);
                    Console.WriteLine($"SendOscMessage3: {addressing} {b}"); break;

                case double doub:
                    saveOSC_Sender.Send(addressing, ((float)doub));
                    Console.WriteLine($"SendOscMessage5: {addressing} {doub}"); break;

                case string s:
                    saveOSC_Sender.Send(addressing, s);
                    Console.WriteLine($"SendOscMessage5: {addressing} {s}"); break;

                default: 
                    Console.WriteLine("Error, no compatible parameter value"); break;
            }

        }


       
    }
}