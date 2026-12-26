using BlobHandles;
using BuildSoft.OscCore;
using SaveOSC.OSC;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Data.Common;
using System.Text;

namespace SaveOSC.SQL_Integration
{
    public class Category : IDisposable
    {
        private SQLite_Connection categorySQL_DB;
        private OSC_Communication OSC;
        private string categoryName;
        private string categoryDatabasePath;

        // Called whenever the tracked parameters changes (add/remove)
        public event Action? ParametersChanged;

        public string Name => categoryName;

        public HashSet <BlobString> parameters=new HashSet<BlobString>();
        public Category(string Name, OSC_Communication master_OSC) {

            //Creates database file
            categoryName = Name;
            categoryDatabasePath = databasePath(Name);
            categorySQL_DB = new(categoryDatabasePath, "ReadWriteCreate", "Private", Name);
            categorySQL_DB.WAL();
            OSC = master_OSC;

            foreach (var address in categorySQL_DB.GetAddresses())
                parameters.Add(new BlobString(address));

            //Event Actions
            master_OSC.receivedParameters += FilterParams;
            master_OSC.reloadAction += updateParametersFromCategory;
            updateParametersFromCategory();
        }

        public void AddParameter(string address)
        {
            if (parameters.Add(new BlobString(address)))
            {
                categorySQL_DB.AddAddress(address);
                ParametersChanged?.Invoke();
            }
        }

        public void RemoveParameter(string address)
        {
            deleteSavedParameter(address);
            ParametersChanged?.Invoke();
        }

        public IEnumerable<string> GetParameterAddresses()
        {
            foreach (var param in parameters)
            {
                yield return param.ToString();
            }
        }

        public void Dispose()
        {
            Dispose(deleteDatabaseFiles: false);
        }

        // Detaches the category from OSC, closes the database, and optionally deletes the db file
        public void Dispose(bool deleteDatabaseFiles)
        {
            // Detach from OSC
            OSC.receivedParameters -= FilterParams;
            OSC.reloadAction -= updateParametersFromCategory;
            parameters.Clear();

            if (categorySQL_DB != null)
            {
                // Flush write-ahead logging into the main db file and close the connection
                try { categorySQL_DB.CheckpointWAL(); } catch {}
                categorySQL_DB.Dispose();
                categorySQL_DB = null;
            }

            // Delete File
            if (deleteDatabaseFiles)
            {
                try
                {
                    DeleteDatabaseFiles();
                }
                catch (Exception error)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"Could not delete category database '{categoryDatabasePath}': {error.Message}");
                }
            }
        }

        private string databasePath(string Name)
        {
            // Looks for folder SaveOSC_Categories to store db files at. If no folder is found, it'll create one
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
            //Searches through the Hashset to find what matching parameters are avalaible to update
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

        public void deleteSavedParameter(string address)
        {
            categorySQL_DB.deleteEntry(address);
            parameters.Remove(new BlobString(address));
        }

        public void ExportDatabase(string destinationPath)
        {
            categorySQL_DB.ExportDatabase(destinationPath);
        }

        // Renames category, SQLite table, database file (and its WAL side files), and updates in-memory name. Throws if the new name is empty, invalid, or already in use
        public void Rename(string newName)
        {
            newName = (newName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(newName)) 
                return;

            if (string.Equals(newName, categoryName, StringComparison.OrdinalIgnoreCase)) 
                return;

            string oldDbPath = categoryDatabasePath;
            string newDbPath = databasePath(newName);

            // Don't overwrite an existing category/database
            if (File.Exists(newDbPath))
                throw new IOException($"A category named '{newName}' already exists.");

            // Rename the table inside the database
            categorySQL_DB.RenameTable(newName);

            // Checkpoint and close in order to move
            try 
                { categorySQL_DB.CheckpointWAL(); } 
            catch {}

            categorySQL_DB.Dispose();
            categorySQL_DB = null;

            // Rename the db file and WAL side files
            File.Move(oldDbPath, newDbPath);
            TryMoveSideFile(oldDbPath + "-wal", newDbPath + "-wal");
            TryMoveSideFile(oldDbPath + "-shm", newDbPath + "-shm");

            // Reopen the database under the new path/name.
            categoryDatabasePath = newDbPath;
            categorySQL_DB = new(newDbPath, "ReadWriteCreate", "Private", newName);
            categorySQL_DB.WAL();

            // Update the displayed name and the UI.
            categoryName = newName;
            ParametersChanged?.Invoke();
        }

        private static void TryMoveSideFile(string from, string to)
        {
            try
            {
                if (File.Exists(from)) File.Move(from, to);
            }
            catch (Exception error)
            {
                System.Diagnostics.Debug.WriteLine($"Could not move side file '{from}': {error.Message}");
            }
        }

        public void DeleteDatabaseFiles()
        {
            if (System.IO.File.Exists(categoryDatabasePath))
                System.IO.File.Delete(categoryDatabasePath);
            if (System.IO.File.Exists(categoryDatabasePath + "-wal"))
                System.IO.File.Delete(categoryDatabasePath + "-wal");
            if (System.IO.File.Exists(categoryDatabasePath + "-shm"))
                System.IO.File.Delete(categoryDatabasePath + "-shm");
        }

    }
}
