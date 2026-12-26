using BlobHandles;
using BuildSoft.OscCore;
using Microsoft.Data.Sqlite;
using SaveOSC.OSC;
using System;
using System.Data;

namespace SaveOSC.SQL_Integration
{

    public class SQLite_Connection : IDisposable 
    {
        public SqliteConnection SQLite_DB;
        private SqliteCommand cachedInsertCommand;
        private SqliteParameter passed_Address;
        private SqliteParameter passed_Value;
        private string tableName;

   
        
        private string QuoteSQL(string identifier)
        {
            return "\"" + identifier.Replace("\"", "\"\"") + "\"";
        }

        public SQLite_Connection(string dbDataSource, string dbModeType, string dbCacheType, string dbCategoryName)
        {
            tableName = dbCategoryName;
            string quotedTable = QuoteSQL(tableName);

            //Initializes the data base
            SQLite_DB = new SqliteConnection($"Data Source={dbDataSource}; Mode = {dbModeType}; Cache = {dbCacheType}; Pooling=False;");
            SQLite_DB.Open();


            // Creates Table to store parameter Address and Value
            using var createCommand = SQLite_DB.CreateCommand();
            createCommand.CommandText =
                $"CREATE TABLE IF NOT EXISTS {quotedTable} (Address TEXT PRIMARY KEY, Value INTEGER);";
            createCommand.ExecuteNonQuery();

            //Cached SQL Command functions
            cached_OscToSQL_PassData(quotedTable);

        }


        public void Dispose()
        {
            cachedInsertCommand?.Dispose();

            SQLite_DB.Close();
            SQLite_DB.Dispose();
        }

        public void WAL()
        {
            //Enables Write Ahead Logging (WAL)
            using (var pragmaCommand = SQLite_DB.CreateCommand()) {  ;
                pragmaCommand.CommandText ="PRAGMA journal_mode=WAL;";
                pragmaCommand.ExecuteNonQuery();
            }
        }

        public void CheckpointWAL()
        {
            // Flush data in the write-ahead log into the main file
            if (SQLite_DB.State != ConnectionState.Open) return;
            using (var pragmaCommand = SQLite_DB.CreateCommand())
            {
                pragmaCommand.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
                pragmaCommand.ExecuteNonQuery();
            }
        }

        public IEnumerable <(string address, object value)> UpdateTable()
        {
            //Sends rows of db table to event action which then passes to OSC sender to restore parameters
            using (var tableUpdate = SQLite_DB.CreateCommand())
            {
                tableUpdate.CommandText = $"SELECT Address, Value FROM {QuoteSQL(tableName)} WHERE Value IS NOT NULL;";

                using (var reader = tableUpdate.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        yield return (reader.GetString(0), reader.GetValue(1)); //address (0) and value(1)
                    }
                }
            }
        }

        
        private void cached_OscToSQL_PassData(string quotedTable)
        {
            /*
            * If Address is the same, it'll keep current Address and update Value to its new state
            * Address and Value received from OscToSQL_PassData()
           */
            cachedInsertCommand = SQLite_DB.CreateCommand();
            cachedInsertCommand.CommandText = $@"
                INSERT INTO {quotedTable} (Address, Value)
                VALUES ($Address, $Value)
                ON CONFLICT (Address) DO UPDATE SET VALUE = excluded.Value;";
            passed_Address = cachedInsertCommand.Parameters.Add("$Address", SqliteType.Text);
            passed_Value = cachedInsertCommand.Parameters.Add("$Value", SqliteType.Integer);
        }
        public void OscToSQL_PassData(BlobString addAddress, OscMessageValues addValue)
        {
            //Executes through cached_OscToSQL_PassData()
            passed_Address.Value = addAddress.ToString();
            passed_Value.Value = OSC_Conversion.ValueConvert(addValue);

            cachedInsertCommand.ExecuteNonQuery();
            
        }

        public void AddAddress(string address)
        {
            using var command = SQLite_DB.CreateCommand();
            command.CommandText = $"INSERT OR IGNORE INTO {QuoteSQL(tableName)} (Address, Value) VALUES (@address, NULL);";
            command.Parameters.AddWithValue("@address", address);
            command.ExecuteNonQuery();
        }

        public void ExportDatabase(string destinationPath)
        {
            using var destination = new SqliteConnection($"Data Source={destinationPath}; Mode=ReadWriteCreate;");
            destination.Open();
            SQLite_DB.BackupDatabase(destination);
        }


        //Rename also updates the cached SQL command automatically (same connection)
        public void RenameTable(string newName)
        {
            if (string.IsNullOrWhiteSpace(newName)) return;
            if (string.Equals(newName, tableName, StringComparison.Ordinal)) return;

            string oldName = tableName;
            tableName = newName;

            using var renameCommand = SQLite_DB.CreateCommand();
            renameCommand.CommandText = $"ALTER TABLE {QuoteSQL(oldName)} RENAME TO {QuoteSQL(newName)};";
            renameCommand.ExecuteNonQuery();

  
            cachedInsertCommand?.Dispose();
            cached_OscToSQL_PassData(QuoteSQL(newName));
        }

        public static string FindCategoryTable(string databasePath)
        {
            using var source = new SqliteConnection($"Data Source={databasePath}; Mode=ReadOnly;");
            source.Open();

            var tableNames = new List<string>();
            using var tables = source.CreateCommand();
            tables.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%';";
            using (var reader = tables.ExecuteReader())
            {
                while (reader.Read())
                    tableNames.Add(reader.GetString(0));
            }

            foreach (var name in tableNames)
            {
                using var columns = source.CreateCommand();
                columns.CommandText = $"PRAGMA table_info({QuoteIdentifier(name)});";
                using var columnReader = columns.ExecuteReader();
                var hasAddress = false;
                var hasValue = false;
                while (columnReader.Read())
                {
                    var columnName = columnReader.GetString(1);
                    hasAddress |= columnName == "Address";
                    hasValue |= columnName == "Value";
                }

                if (hasAddress && hasValue)
                    return name;
            }

            throw new InvalidDataException("The selected file does not contain a SaveOSC category table.");
        }

        public static void CopyDatabase(string sourcePath, string destinationPath)
        {
            using var source = new SqliteConnection($"Data Source={sourcePath}; Mode=ReadOnly;");
            using var destination = new SqliteConnection($"Data Source={destinationPath}; Mode=ReadWriteCreate;");
            source.Open();
            destination.Open();
            source.BackupDatabase(destination);
        }

        private static string QuoteIdentifier(string identifier)
        {
            return "\"" + identifier.Replace("\"", "\"\"") + "\"";
        }


        public void deleteEntry(string Address)
        {
            using var deleteCommand = SQLite_DB.CreateCommand();
            deleteCommand.CommandText = $"DELETE FROM {QuoteSQL(tableName)} WHERE Address = @addr;";
            deleteCommand.Parameters.AddWithValue("@addr", Address);
            deleteCommand.ExecuteNonQuery();
        }

        public IEnumerable<string> GetAddresses()
        {
            using var cmd = SQLite_DB.CreateCommand();
            cmd.CommandText = $"SELECT Address FROM {QuoteSQL(tableName)};";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                yield return reader.GetString(0);
            }
        }

        


    }
}