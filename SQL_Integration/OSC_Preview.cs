using BlobHandles;
using SaveOSC_Communication;
using System;

namespace SaveOSC.SQL_Integration
{
    public class PreviewWindow
    {
        private SQLite_Connection OSC_SQLPassing = new("SaveOSC_Preview", "Memory", "Shared", "Save_OSC_Preview");
        OSC_Communication OSC;

        public PreviewWindow(OSC_Communication master_OSC)
        {
            OSC = master_OSC;
            OSC.receivedParameters += OscDataSubscribe;
        }

        public void Dispose()
        {
            OSC_SQLPassing?.Dispose();
            OSC.receivedParameters -= OscDataSubscribe;
        }


        private void OscDataSubscribe(BlobString address, object value)
        {
            if (address == OSC.reloadCondition)
            {
                OSC_SQLPassing.ClearDB();
            }
            Console.Clear();

            OSC_SQLPassing.OscToSQL_PassData(address, value);
            OSC_SQLPassing.ReadTable();
        }


    }
}
