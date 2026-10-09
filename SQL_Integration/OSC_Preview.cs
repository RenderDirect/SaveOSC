using BlobHandles;
using BuildSoft.OscCore;
using SaveOSC.OSC;
using System;
using System.Net.WebSockets;

namespace SaveOSC.SQL_Integration
{
    public class PreviewWindow : IDisposable
    {
        OSC_Communication OSC;
        public Dictionary<string, object> PreviewDisplayDictionary = new();
        public PreviewWindow(OSC_Communication master_OSC)
        {
            OSC = master_OSC;
            OSC.receivedParameters += OscDataSubscribe;
        }

        public void Dispose()
        {
            //SQLitePreviewDB?.Dispose();
            OSC.receivedParameters -= OscDataSubscribe;
        }

        private void OscDataSubscribe(BlobString address, OscMessageValues value)
        {
            if (address == OSC.reloadCondition)
            {
                PreviewDisplayDictionary.Clear();
            }
            Console.Clear();

            string BlobToString=address.ToString();
                PreviewDisplayDictionary[BlobToString] = OSC_Conversion.ValueConvert(value);


            foreach (var(addr,valu) in PreviewDisplayDictionary) {
                Console.WriteLine($"Address: {addr}, Value: {valu}");
            }

        }

    }
}
