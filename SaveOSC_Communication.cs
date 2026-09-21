using BlobHandles;
using BuildSoft.OscCore;
using Newtonsoft.Json.Linq;
using SaveOSC.SQL_Integration;
using System.Collections.Generic;
using System.Net;
using System.Text;



namespace SaveOSC_Communication { 
    public class OSC_Communication
    {
        public OscServer oSC_Receiver;
        private OscClient saveOSC_Sender;
        public event Action<BlobString, object> receivedParameters;
        public event Action reloadAction;
        public static string OscHost = "127.0.0.1";
        public static int sendingPort = 9000;
        public static int receivingPort = 9001;
        static string[] blacklist = { "SyncDataBool", "SyncDataNum", "TC_current_tracking", "Velocity", "Angular", "Go/", "Grounded", "Voice", "Upright", "Viseme" };
        


        //Blacklists unwanted values from being passthrough
        //public BlobString[] blacklist = new BlobString[] {
        //    new BlobString("/avatar/parameters/VF52_SyncData"),
        //    new BlobString("SyncIndex"),
        //    new BlobString("current_tracking"),
        //    new BlobString("FT"),
        //    new BlobString("Velocity"),
        //    new BlobString("Angular"),
        //    new BlobString("Go/"),
        //    new BlobString("Grounded"),
        //    new BlobString("Upright"),
        //    new BlobString("Viseme"),
        //    new BlobString("Voice")
        //};
        public BlobString reloadCondition = new("/avatar/change");
        


        public OSC_Communication()
        {
            //OSC Receiving port
            oSC_Receiver = OscServer.GetOrCreate(receivingPort);

            //OSC Sending Port
            saveOSC_Sender = new OscClient(OscHost, sendingPort);

            byte[][] blacklistConvert = new byte[blacklist.Length][];
            for (int i = 0; i < blacklist.Length; i++) 
            {
                blacklistConvert[i]=Encoding.UTF8.GetBytes(blacklist[i]);
            }

            //I'm tired boss
                ListenLoop();
            


        }
    
        private void ListenLoop()
        {

            oSC_Receiver.AddMonitorCallback((address, value) =>
            {
                //ReadOnlySpan<byte> addressSpan = address;
                //
                //
                //foreach (string item in blacklist)
                //{
                //    if (address.ToString().Contains(item))
                //    {
                //        return;
                //    }
                //}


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

                object? actualValue = value.GetTypeTag(0) switch
                {
                    TypeTag.Float32 => value.ReadFloatElement(0),
                    TypeTag.Int32 => value.ReadIntElement(0),
                    TypeTag.True => true,
                    TypeTag.False => false,
                    TypeTag.String => value.ReadStringElement(0),
                    _ => null
                };

                if (actualValue != null) 
                {
                    receivedParameters?.Invoke(address, actualValue);
                }
               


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