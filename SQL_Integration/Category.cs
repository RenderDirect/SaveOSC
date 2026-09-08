using SaveOSC_Communication;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Text;

namespace SaveOSC.SQL_Integration
{
    public class Category
    {
        private SQLite_Connection CreateCategory;
        private OSC_Communication OSC;
        public Category(string Name, OSC_Communication master_OSC) {

            //Creates database file
            CreateCategory = new(databasePath(Name), "ReadWriteCreate", "Private", Name);
            CreateCategory.WAL();
            OSC = master_OSC;

            master_OSC.receivedParameters += ReadParams;
        }

        public void Dispose()
        {
            CreateCategory?.Dispose();
            OSC.receivedParameters -= ReadParams;
        }

        private string databasePath(string Name)
        {
            //Looks for folder SaveOSC_Categories to store .db files at. If no folder is found, it'll create one
            string targetFolder = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SaveOSC_Categories");
            if (!System.IO.Directory.Exists(targetFolder))
            {
                System.IO.Directory.CreateDirectory(targetFolder);
            }
            string exactFilePath = System.IO.Path.Combine(targetFolder, $"{Name}.db");

            return exactFilePath;
        }

        private void ReadParams(string address, object value)
        {
            //Searches through the array to find what matching parameters are avalaible to update
            foreach (string param in CreateCategory.Parameters)
            {
                if (address.Contains($"/parameters/{param}"))
                {
                    CreateCategory.OscToSQL_PassData(address, value);
                }
            }
        }


    }
}
