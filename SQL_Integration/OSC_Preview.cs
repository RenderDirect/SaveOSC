using BlobHandles;
using BuildSoft.OscCore;
using SaveOSC.OSC;
using System;

namespace SaveOSC.SQL_Integration
{
    public class PreviewWindow : IDisposable
    {
        private SQLite_Connection SQLitePreviewDB = new("SaveOSC_Preview", "Memory", "Shared", "Save_OSC_Preview");
        OSC_Communication OSC;

        public PreviewWindow(OSC_Communication master_OSC)
        {
            OSC = master_OSC;
            OSC.receivedParameters += OscDataSubscribe;
        }

        public void Dispose()
        {
            SQLitePreviewDB?.Dispose();
            OSC.receivedParameters -= OscDataSubscribe;
        }


        private void OscDataSubscribe(BlobString address, OscMessageValues value)
        {
            if (address == OSC.reloadCondition)
            {
                SQLitePreviewDB.ClearDB();
            }
            Console.Clear();
                
            
            SQLitePreviewDB.OscToSQL_PassData(address.ToString(), value);
            ReadTable();


        }

        public void ReadTable()
        {
            //Executes through cached_OscToSQL_PassData()
            //loops though DB to write addresses and values into terminal 
            Console.Clear();
            {
                using (var readCommand = SQLitePreviewDB.SQLite_DB.CreateCommand())
                {
                    readCommand.CommandText = $"SELECT Address,Value FROM Save_OSC_Preview;";
                    using (var reader = readCommand.ExecuteReader())
                    {
                        //Runs before loop to clear prior elements from console that are not in DB anymore.
        
                        while (reader.Read())
                        {
        
                            string address = reader.GetString(0);
                            object value = reader.GetString(1);
        
        
                            Console.WriteLine($"Address: {address}, Value: {value}");
                        }
                    }
                }
            }
        }

    }
}
