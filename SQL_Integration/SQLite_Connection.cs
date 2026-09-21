using BlobHandles;
using Microsoft.Data.Sqlite;
using System;
using System.Data;

namespace SaveOSC.SQL_Integration
{

    public class SQLite_Connection : IDisposable 
    {
        private SqliteConnection dbConnection;
        private SqliteCommand cachedInsertCommand;
        private SqliteParameter passed_Address;
        private SqliteParameter passed_Value;
        private string tableName;



        public SQLite_Connection(string dbDataSource, string dbModeType, string dbCacheType, string dbCategoryName)
        {
            tableName = dbCategoryName;

            //Initializes the data base with the designated source,types, and name
            dbConnection = new SqliteConnection($"Data Source={dbDataSource}; Mode = {dbModeType}; Cache = {dbCacheType}");
            dbConnection.Open();

            
            // Creates Table to store parameter Address and Value
            using var createCommand = dbConnection.CreateCommand();
            createCommand.CommandText =
                $"CREATE TABLE IF NOT EXISTS {tableName} (Address TEXT PRIMARY KEY, Value INTEGER)";
            createCommand.ExecuteNonQuery();

            //Cached SQL Command functions
            cached_OscToSQL_PassData();

        }


        public void Dispose()
        {
            cachedInsertCommand?.Dispose();


            dbConnection.Close();
            dbConnection.Dispose();
        }

        public void WAL()
        {
            //Enables Write Ahead Logging (WAL)
            using (var pragmaCommand = dbConnection.CreateCommand()) {  ;
                pragmaCommand.CommandText ="PRAGMA journal_mode=WAL;";
                pragmaCommand.ExecuteNonQuery();
            }
        }

        public void ReadTable()
        {
            //Executes through cached_OscToSQL_PassData()
            //loops though DB to write addresses and values into terminal 
            Console.Clear();
            {
                using (var readCommand = dbConnection.CreateCommand())
                {
                    readCommand.CommandText = $"SELECT Address,Value FROM {tableName}";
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

        public IEnumerable <(string address, object value)> UpdateTable()
        {
            //Sends rows of db table to event action which then passes to OSC sender to restore parameters
            using (var tableUpdate = dbConnection.CreateCommand())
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
            cachedInsertCommand = dbConnection.CreateCommand();
            cachedInsertCommand.CommandText = $@"
                INSERT INTO {tableName} (Address, Value)
                VALUES ($Address, $Value)
                ON CONFLICT (Address) DO UPDATE SET VALUE = excluded.Value";
            passed_Address = cachedInsertCommand.Parameters.Add("$Address", SqliteType.Text);
            passed_Value = cachedInsertCommand.Parameters.Add("$Value", SqliteType.Integer);
        }
        public void OscToSQL_PassData(BlobString addAddress, object addValue)
        {
            //Executes through cached_OscToSQL_PassData()
            passed_Address.Value = addAddress.ToString();
            passed_Value.Value = addValue;

            cachedInsertCommand.ExecuteNonQuery();
            
        }


        public void ClearDB()
        {
            //Clears Preview Database
            using (var clearCommand = dbConnection.CreateCommand())
            {
                clearCommand.CommandText = $"DELETE FROM {tableName}";
                clearCommand.ExecuteNonQuery();
            }
        }


    }
}