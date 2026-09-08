using Microsoft.Data.Sqlite;
using System;

namespace SaveOSC.SQL_Integration
{

    public class SQLite_Connection : IDisposable 
    {
        private SqliteConnection dbConnection;
        private SqliteCommand cachedInsertCommand;
        private SqliteParameter passed_Address;
        private SqliteParameter passed_Value;
        private SqliteCommand cachedSelectCommand;
        private SqliteCommand cachedClearCommand;
        private SqliteCommand cachedUpdateCommand;
        private string TableName;
        public string[] Parameters;


        public SQLite_Connection(string dbDataSource, string dbModeType, string dbCacheType, string dbCategoryName)
        {
            TableName = dbCategoryName;

            //Initializes the data base with the designated source,types, and name
            dbConnection = new SqliteConnection($"Data Source={dbDataSource}; Mode = {dbModeType}; Cache = {dbCacheType}");
            dbConnection.Open();

            
            // Creates Table to store parameter Address and Value
            using var createCommand = dbConnection.CreateCommand();
            createCommand.CommandText =
                $"CREATE TABLE IF NOT EXISTS {TableName} (Address TEXT PRIMARY KEY, Value INTEGER)";
            createCommand.ExecuteNonQuery();

            //Cached SQL Command functions
            cached_OscToSQL_PassData();
            cached_ReadTable();
        }


        public void Dispose()
        {
            cachedInsertCommand?.Dispose();
            cachedSelectCommand?.Dispose();

            dbConnection.Close();
            dbConnection.Dispose();
        }

        public void WAL()
        {
            //Enables Write Ahead Logging (WAL)
            using var pragmaCommand = dbConnection.CreateCommand();
            pragmaCommand.CommandText =
                "PRAGMA journal_mode=WAL;";
            pragmaCommand.ExecuteNonQuery();
        }


        private void cached_ReadTable()
        {
            cachedSelectCommand = dbConnection.CreateCommand();
            cachedSelectCommand.CommandText = $"SELECT Address, Value FROM {TableName}";
        }
        private void ReadTable()
        {
            //Executes through cached_OscToSQL_PassData()
            //loops though DB to write addresses and values into terminal 
            using (var reader = cachedSelectCommand.ExecuteReader())
            {
                Console.Clear();
                //Runs before loop to clear prior elements from console that are not in DB anymore.
                while (reader.Read())
                {

                    string address = reader.GetString(0);
                    string val = reader.GetString(1);

                    Console.WriteLine($"Address: {address}, Value: {val}");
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
                INSERT INTO {TableName} (Address, Value)
                VALUES ($Address, $Value)
                ON CONFLICT (Address) DO UPDATE SET VALUE = excluded.Value";
            passed_Address = cachedInsertCommand.Parameters.Add("$Address", SqliteType.Text);
            passed_Value = cachedInsertCommand.Parameters.Add("$Value", SqliteType.Integer);
        }
        public void OscToSQL_PassData(string addAddress, object addValue)
        {
            //Executes through cached_OscToSQL_PassData()
            passed_Address.Value = addAddress;
            passed_Value.Value = addValue;

            cachedInsertCommand.ExecuteNonQuery();
            ReadTable();
        }


        public void ClearDB()
        {
            //Clears Preview Database
            cachedClearCommand = dbConnection.CreateCommand();
            cachedClearCommand.CommandText = $@"
            DELETE FROM {TableName}";
            cachedClearCommand.ExecuteNonQuery();
        }


    }
}