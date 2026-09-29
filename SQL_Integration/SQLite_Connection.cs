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



        public SQLite_Connection(string dbDataSource, string dbModeType, string dbCacheType, string dbCategoryName)
        {
            tableName = dbCategoryName;

            //Initializes the data base with the designated source,types, and name
            SQLite_DB = new SqliteConnection($"Data Source={dbDataSource}; Mode = {dbModeType}; Cache = {dbCacheType};");
            SQLite_DB.Open();

            
            // Creates Table to store parameter Address and Value
            using var createCommand = SQLite_DB.CreateCommand();
            createCommand.CommandText =
                $"CREATE TABLE IF NOT EXISTS {tableName} (Address TEXT PRIMARY KEY, Value INTEGER);";
            createCommand.ExecuteNonQuery();

            //Cached SQL Command functions
            cached_OscToSQL_PassData();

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

        public IEnumerable <(string address, object value)> UpdateTable()
        {
            //Sends rows of db table to event action which then passes to OSC sender to restore parameters
            using (var tableUpdate = SQLite_DB.CreateCommand())
            {
                tableUpdate.CommandText = $"SELECT Address, Value FROM {tableName};";

                using (var reader = tableUpdate.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        yield return (reader.GetString(0), reader.GetValue(1)); //address (0) and value(1)
                    }
                }
            }
        }

        
        private void cached_OscToSQL_PassData()
        {
            /*
            * If Address is the same, it'll keep current Address and update Value to its new state
            * Address and Value received from OscToSQL_PassData()
           */
            cachedInsertCommand = SQLite_DB.CreateCommand();
            cachedInsertCommand.CommandText = $@"
                INSERT INTO {tableName} (Address, Value)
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

        public void OscToSQL_PassData(string addAddress, OscMessageValues addValue)
        {
            //Executes through cached_OscToSQL_PassData()

            passed_Address.Value = addAddress;
            passed_Value.Value = OSC_Conversion.ValueConvert(addValue);

            cachedInsertCommand.ExecuteNonQuery();

        }



        public void ClearDB()
        {
            //Clears Preview Database
            using (var clearCommand = SQLite_DB.CreateCommand())
            {
                clearCommand.CommandText = $"DELETE FROM {tableName};";
                clearCommand.ExecuteNonQuery();
            }
        }


    }
}