using Microsoft.Data.Sqlite;

namespace ProjektOI;
// narazie request tokeny zapisywane są w bazie danych, tam trzymane i nnie usuwane
// one aktywne są i tak tylko pol godziny, ale latwiej bylo narazie tak zrobic
// pozniej pomysli sieco zrobic zeby ich nie trzymac, albo usuwac je moze z bazy po uzyciu
public class DatabaseManager
{
    private SqliteConnection connection;
    private DataEncryptor dataEncryptor;

    public DatabaseManager(DataEncryptor dataEncryptor)
    {
        this.dataEncryptor = dataEncryptor;
        connection = new SqliteConnection("Data Source=database.db;");
        connection.Open();
        
    }

    public void CreateDatabase()
    {

        var createTable = connection.CreateCommand();
        createTable.CommandText =
            @"CREATE TABLE IF NOT EXISTS usersInfo (
    discordID INTEGER PRIMARY KEY,
    authToken TEXT NOT NULL,
    authTokenSecret TEXT NOT NULL
 );
   CREATE TABLE IF NOT EXISTS timetable (
        id INTEGER PRIMARY KEY AUTOINCREMENT,
        discordID INTEGER NOT NULL,
        name TEXT,
        start_time TEXT NOT NULL,
        end_time TEXT NOT NULL,
        room_number TEXT,
        building_name TEXT,
        group_number TEXT,
        UNIQUE (discordID, start_time, end_time, name)
);
CREATE TABLE IF NOT EXISTS usersRequest (
    discordID INTEGER PRIMARY KEY,
    requestToken TEXT NOT NULL,
    requestTokenSecret TEXT NOT NULL
)  ;
        CREATE TABLE IF NOT EXISTS userTasks (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            discordID INTEGER NOT NULL,
            channelID INTEGER NOT NULL,
            name TEXT NOT NULL,
            deadlineUtc TEXT NOT NULL,
            reminderUtc TEXT NOT NULL,
            reminderSent INTEGER NOT NULL DEFAULT 0
            );
CREATE TABLE IF NOT EXISTS finalGrades (
    discordID INTEGER NOT NULL,
    examId INTEGER NOT NULL,
    sessionNumber INTEGER NOT NULL,
    valueSymbol TEXT,
    comment TEXT,
    dateModified TEXT,
    course TEXT,
    PRIMARY KEY (discordID, examId, sessionNumber)
);
CREATE TABLE IF NOT EXISTS testPoints (
    discordID INTEGER NOT NULL,
    points TEXT,
    nodeID INTEGER NOT NULL,
    comment TEXT,
    lastChanged TEXT,
    PRIMARY KEY (discordID, nodeID)
    
)";
        
        createTable.ExecuteNonQuery();
    }

    public void InsertUsersData(ulong discordID, string authToken, string authTokenSecret)
    {
        lock (connection)
        {
            string authTokenEncrypted = dataEncryptor.Encrypt(authToken);
            string authTokenSecretEncrypted = dataEncryptor.Encrypt(authTokenSecret);
            var insertData = connection.CreateCommand();
            insertData.CommandText =
                "INSERT OR REPLACE INTO usersInfo (discordID, authToken, authTokenSecret) VALUES (@discordID, @authToken, @authTokenSecret)";
            insertData.Parameters.AddWithValue("@discordID", discordID);
            insertData.Parameters.AddWithValue("@authToken", authTokenEncrypted);
            insertData.Parameters.AddWithValue("@authTokenSecret", authTokenSecretEncrypted);
            insertData.ExecuteNonQuery();
        }
    }

    public void InsertTimetableData(ulong discordID, string name, string start_time, string end_time,
        string room_number, string building_name, string group_number)
    {
        lock (connection)
        {
            var insertData = connection.CreateCommand();
            insertData.CommandText =
                "INSERT OR IGNORE INTO timetable (discordID, name, start_time, end_time, room_number, building_name, group_number) VALUES (@discordID, @name, @start_time, @end_time, @room_number, @building_name, @group_number)";
            insertData.Parameters.AddWithValue("@discordID", (long)discordID);
            insertData.Parameters.AddWithValue("@name", name);
            insertData.Parameters.AddWithValue("@start_time", start_time);
            insertData.Parameters.AddWithValue("@end_time", end_time);
            insertData.Parameters.AddWithValue("@room_number", room_number);
            insertData.Parameters.AddWithValue("@building_name", building_name);
            insertData.Parameters.AddWithValue("@group_number", group_number);
            insertData.ExecuteNonQuery();
        }
    }

    public void InsertUsersRequest(ulong discordID, string requestToken, string requestTokenSecret)
    {
        lock (connection)
        {
            string requestTokenEncrypted = dataEncryptor.Encrypt(requestToken);
            string requestTokenSecretEncrypted = dataEncryptor.Encrypt(requestTokenSecret);
            var insertData = connection.CreateCommand();
            insertData.CommandText =
                "INSERT OR REPLACE INTO usersRequest (discordID, requestToken, requestTokenSecret) VALUES (@discordID, @requestToken, @requestTokenSecret)";
            insertData.Parameters.AddWithValue("@discordID", discordID);
            insertData.Parameters.AddWithValue("@requestToken", requestTokenEncrypted);
            insertData.Parameters.AddWithValue("@requestTokenSecret", requestTokenSecretEncrypted);
            insertData.ExecuteNonQuery();
        }
    }

    public (string? requestToken, string? requestTokenSecret) SelectUsersRequest(ulong discordID)
    {
        lock (connection)
        {
            var selectData = connection.CreateCommand();
            selectData.CommandText =
                "SELECT requestToken, requestTokenSecret FROM usersRequest WHERE discordID = @discordID";
            selectData.Parameters.AddWithValue("@discordID", discordID);
            var reader = selectData.ExecuteReader();
            string requestToken = null;
            string requestTokenSecret = null;
            while (reader.Read())
            {
                requestToken = reader.GetString(0);
                requestTokenSecret = reader.GetString(1);
            }
            string requestTokenDecrypted = dataEncryptor.Decrypt(requestToken);
            string requestTokenSecretDecrypted = dataEncryptor.Decrypt(requestTokenSecret);

            return (requestTokenDecrypted, requestTokenSecretDecrypted);
        }
    }
    public (string? authToken, string? authTokenSecret) SelectUsersData(ulong discordID)
    {
        lock (connection)
        {
            var selectData = connection.CreateCommand();
            selectData.CommandText =
                "SELECT authToken, authTokenSecret FROM usersInfo WHERE discordID = @discordID";
            selectData.Parameters.AddWithValue("@discordID", discordID);
            var reader = selectData.ExecuteReader();
            string authToken = null;
            string authTokenSecret = null;
            while (reader.Read())
            {
                authToken = reader.GetString(0);
                authTokenSecret = reader.GetString(1);
            }
            string authTokenDecrypted = dataEncryptor.Decrypt(authToken);
            string authTokenSecretDecrypted = dataEncryptor.Decrypt(authTokenSecret);

            return (authTokenDecrypted, authTokenSecretDecrypted);
        }
    }

    public void InsertUserTasks(UserTask task)
    {
        lock (connection)
        {
            var command = connection.CreateCommand();
            command.CommandText =
                "INSERT INTO userTasks (discordID, channelID, name, deadlineUtc, reminderUtc) VALUES (@discordID, @channelID, @name, @deadlineUtc, @reminderUtc)";
            command.Parameters.AddWithValue("@discordID", (long)task.UserId);
            command.Parameters.AddWithValue("@channelID", (long)task.ChannelId);
            command.Parameters.AddWithValue("@name", task.Name);
            command.Parameters.AddWithValue("@deadlineUtc", task.Deadline.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffffffZ"));
            command.Parameters.AddWithValue("@reminderUtc", task.ReminderTime.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffffffZ"));
            command.ExecuteNonQuery();
        }
    }

    public List<UserTask> SelectUserTasks()
    {
        lock (connection)
        {
            var command = connection.CreateCommand();
            command.CommandText = 
                "SELECT id, discordID, channelID, name, deadlineUtc, reminderUtc FROM userTasks " +
                "WHERE reminderSent = 0 AND reminderUtc <= @now";
            command.Parameters.AddWithValue("@now", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffffffZ"));
            var list = new List<UserTask>();
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new UserTask
                {
                    Id = reader.GetInt64(0),
                    UserId = (ulong)reader.GetInt64(1),
                    ChannelId = (ulong)reader.GetInt64(2),
                    Name = reader.GetString(3),
                    Deadline = DateTime.Parse(reader.GetString(4), null, System.Globalization.DateTimeStyles.RoundtripKind),
                    ReminderTime = DateTime.Parse(reader.GetString(5), null, System.Globalization.DateTimeStyles.RoundtripKind)
                });
            }
            return list;
        }
    }
    public void MarkTaskSent(long id)
    {
        lock (connection)
        {
            var command = connection.CreateCommand();
            command.CommandText = "UPDATE userTasks SET reminderSent = 1 WHERE id = @id";
            command.Parameters.AddWithValue("@id", id);
            command.ExecuteNonQuery();
        }
    }

    public List<ulong> SelectAllUsers() //potrzebne do ocen, sprawdza jaki user jest w bazie i komu wyslac wiadomosc
    {
        lock (connection)
        {
            var command = connection.CreateCommand();
            command.CommandText = "SELECT discordID FROM usersInfo";
            var list = new List<ulong>();
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                list.Add((ulong)reader.GetInt64(0));
            }
            return list;
        }
    }

    public bool IsGradeInitialized(ulong discordID)
    {
        lock (connection)
        {
            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT 1 FROM finalGrades WHERE discordID = @discordID AND examId = -1";
            cmd.Parameters.AddWithValue("@discordID", (long)discordID);
            return cmd.ExecuteScalar() != null;
        }
    }

    public bool IsTestInitialized(ulong discordID)
    {
        lock (connection)
        {
            var command = connection.CreateCommand();
            command.CommandText = "SELECT 1 FROM testPoints WHERE discordID = @discordID AND nodeID = -1";
            command.Parameters.AddWithValue("@discordID", (long)discordID);
            return command.ExecuteScalar() != null;
        }
    }
    public (bool exists, string? symbol, string? comment, string? dateModified) GetFinalGrade(ulong discordID, long examId, long session)
    {
        lock (connection)
        {
            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT valueSymbol, comment, dateModified FROM finalGrades WHERE discordID = @discordID AND examId = @e AND sessionNumber = @s";
            cmd.Parameters.AddWithValue("@discordID", (long)discordID);
            cmd.Parameters.AddWithValue("@e", examId);
            cmd.Parameters.AddWithValue("@s", session);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return (false, null, null, null);
            return (true,
                dataEncryptor.Decrypt(r.IsDBNull(0) ? null : r.GetString(0)),
                r.IsDBNull(1) ? null : r.GetString(1),
                r.IsDBNull(2) ? null : r.GetString(2));
        }
    }

    public void SaveFinalGrade(ulong discordID, long examId, long session, string? symbol, string? comment, string? dateModified, string? course)
    {
        lock (connection)
        {
            string symbolEncrypted = dataEncryptor.Encrypt(symbol);
            var cmd = connection.CreateCommand();
            cmd.CommandText = "INSERT OR REPLACE INTO finalGrades (discordID, examId, sessionNumber, valueSymbol, comment, dateModified, course) VALUES (@discordID, @e, @s, @v, @c, @d, @k)";
            cmd.Parameters.AddWithValue("@discordID", (long)discordID);
            cmd.Parameters.AddWithValue("@e", examId);
            cmd.Parameters.AddWithValue("@s", session);
            cmd.Parameters.AddWithValue("@v", (object?)symbolEncrypted ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@c", (object?)comment ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@d", (object?)dateModified ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@k", (object?)course ?? DBNull.Value);
            cmd.ExecuteNonQuery();
        }
    }
    public (bool exists, string? points, string? comment, string? lastChanged) GetTestPoints(ulong discordID,
        long nodeId)
    {
        lock (connection)
        {
            var command = connection.CreateCommand();
            command.CommandText = "SELECT points, comment, lastChanged FROM testPoints WHERE discordID = @discordID AND nodeID = @nodeId";
            command.Parameters.AddWithValue("@discordID", (long)discordID);
            command.Parameters.AddWithValue("@nodeId", nodeId);
            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                return (true, dataEncryptor.Decrypt(reader.IsDBNull(0) ? null : reader.GetString(0)),
                    reader.IsDBNull(1) ? null : reader.GetString(1),
                    reader.IsDBNull(2) ? null : reader.GetString(2));
            }
            return (false, null, null, null);
        }
    }

    public void SaveTestPoints(ulong discordID, long nodeId, string? points, string? comment, string? lastChanged)
    {
        lock (connection)
        {
            string pointsEncrypted = dataEncryptor.Encrypt(points);
            var command = connection.CreateCommand();
            command.CommandText = "INSERT OR REPLACE INTO testPoints (discordID, nodeID, points, comment, lastChanged) VALUES (@discordID, @nodeId, @points, @comment, @lastChanged)";
            command.Parameters.AddWithValue("@discordID", (long)discordID);
            command.Parameters.AddWithValue("@nodeId", nodeId);
            command.Parameters.AddWithValue("@points", (object?)pointsEncrypted ?? DBNull.Value);
            command.Parameters.AddWithValue("@comment", (object?)comment ?? DBNull.Value);
            command.Parameters.AddWithValue("@lastChanged", (object?)lastChanged ?? DBNull.Value);
            command.ExecuteNonQuery();
        }
    }
    
    public void SetTestsInitialized(ulong id) => SaveTestPoints(id, -1, null, null, null);
    public void SetFinalGradeInitialized(ulong id) => SaveFinalGrade(id, -1, -1, null, null, null, null);

    

}