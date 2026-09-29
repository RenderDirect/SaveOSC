using BlobHandles;
using BuildSoft.OscCore;
using SaveOSC.OSC;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Text;

namespace SaveOSC.SQL_Integration
{
    public class Category : IDisposable
    {
        private SQLite_Connection categorySQL_DB;
        private OSC_Communication OSC;
        //public string[] parameters;
        public HashSet <BlobString> parameters=new HashSet<BlobString>();
        public Category(string Name, OSC_Communication master_OSC) {

            //Creates database file
            categorySQL_DB = new(databasePath(Name), "ReadWriteCreate", "Private", Name);
            categorySQL_DB.WAL();
            OSC = master_OSC;

            //Event Actions
            master_OSC.receivedParameters += FilterParams;
            master_OSC.reloadAction += updateParametersFromCategory;
            updateParametersFromCategory();
        }

        public void Dispose()
        {
            //Dispose runs categorySQL_DB dispose and cleans event actions
            categorySQL_DB?.Dispose();
            OSC.receivedParameters -= FilterParams;
            OSC.reloadAction -= updateParametersFromCategory;
        }

        private string databasePath(string Name)
        {
            //Looks for folder SaveOSC_Categories to store .db files at. If no folder is found, it'll create one
            string targetFolder = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SaveOSC_Categories");
            if (!System.IO.Directory.Exists(targetFolder))
            {
                System.IO.Directory.CreateDirectory(targetFolder);
            }
            string filePath = System.IO.Path.Combine(targetFolder, $"{Name}.db");

            return filePath;
        }

        private void FilterParams(BlobString address, OscMessageValues value)
        {
            //Searches through the array to find what matching parameters are avalaible to update
            //Database Input
                if (parameters.Contains(address))
                {
                    categorySQL_DB.OscToSQL_PassData(address, value);
                }
        }


        public void updateParametersFromCategory()
        {
            //Sends value from Enumerate to OSC sender
            //Database Output
            foreach (var (address, value) in categorySQL_DB.UpdateTable())
            {
                OSC.SendOscMessage(address, value);
            }
        }


    }
}
