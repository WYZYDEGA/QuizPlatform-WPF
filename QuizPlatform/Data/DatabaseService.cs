using Microsoft.Data.Sqlite;
using QuizPlatform.Models;

namespace QuizPlatform.Data
{
    public class DatabaseService
    {
        private readonly string _connStr = "Data Source=quiz.db";

        public DatabaseService()
        {
            InitializeDatabase();
            SeedIfEmpty();
        }

        private SqliteConnection Open()
        {
            var c = new SqliteConnection(_connStr);
            c.Open();
            return c;
        }

        private void InitializeDatabase()
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS Users (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Login TEXT NOT NULL UNIQUE,
                    Password TEXT NOT NULL,
                    FullName TEXT NOT NULL,
                    Role TEXT NOT NULL
                );
                CREATE TABLE IF NOT EXISTS Tests (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    AuthorId INTEGER NOT NULL,
                    Title TEXT NOT NULL,
                    Description TEXT,
                    TimeLimitMinutes INTEGER NOT NULL DEFAULT 30,
                    FOREIGN KEY(AuthorId) REFERENCES Users(Id)
                );
                CREATE TABLE IF NOT EXISTS Questions (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    TestId INTEGER NOT NULL,
                    Text TEXT NOT NULL,
                    Type TEXT NOT NULL,
                    Points INTEGER NOT NULL DEFAULT 1,
                    FOREIGN KEY(TestId) REFERENCES Tests(Id)
                );
                CREATE TABLE IF NOT EXISTS AnswerOptions (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    QuestionId INTEGER NOT NULL,
                    Text TEXT NOT NULL,
                    IsCorrect INTEGER NOT NULL DEFAULT 0,
                    FOREIGN KEY(QuestionId) REFERENCES Questions(Id)
                );
                CREATE TABLE IF NOT EXISTS Attempts (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    TestId INTEGER NOT NULL,
                    StudentId INTEGER NOT NULL,
                    StartedAt TEXT NOT NULL,
                    FinishedAt TEXT,
                    Score INTEGER NOT NULL DEFAULT 0,
                    MaxScore INTEGER NOT NULL DEFAULT 0,
                    FOREIGN KEY(TestId) REFERENCES Tests(Id),
                    FOREIGN KEY(StudentId) REFERENCES Users(Id)
                );
                CREATE TABLE IF NOT EXISTS UserAnswers (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    AttemptId INTEGER NOT NULL,
                    QuestionId INTEGER NOT NULL,
                    Value TEXT,
                    IsCorrect INTEGER NOT NULL DEFAULT 0,
                    EarnedPoints INTEGER NOT NULL DEFAULT 0,
                    FOREIGN KEY(AttemptId) REFERENCES Attempts(Id),
                    FOREIGN KEY(QuestionId) REFERENCES Questions(Id)
                );";
            cmd.ExecuteNonQuery();
        }

        private void SeedIfEmpty()
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM Users;";
            var count = Convert.ToInt64(cmd.ExecuteScalar());

            if (count == 0)
            {
                using var ins = c.CreateCommand();
                ins.CommandText = @"
            INSERT INTO Users (Login, Password, FullName, Role) VALUES
            ('Teacher', '000', 'Teacher', 'teacher'),
            ('Student1', '123', 'Student1', 'student'),
            ('Student2', '456', 'Student2', 'student'),
            ('Student3', '789', 'Student3', 'student');";

                ins.ExecuteNonQuery();
            }
        }

        //пользователи
        public User? Authenticate(string login, string password)
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT Id,Login,Password,FullName,Role FROM Users WHERE lower(Login)=$l AND Password=$p;";
            cmd.Parameters.AddWithValue("$l", login.Trim().ToLower());
            cmd.Parameters.AddWithValue("$p", password);
            using var r = cmd.ExecuteReader();
            if (r.Read())
                return new User
                {
                    Id = r.GetInt32(0),
                    Login = r.GetString(1),
                    Password = r.GetString(2),
                    FullName = r.GetString(3),
                    Role = r.GetString(4)
                };
            return null;
        }
        public bool Register(string login, string password, string role)
        {
            using var c = Open();
            using var check = c.CreateCommand();
            check.CommandText = "SELECT COUNT(*) FROM Users WHERE lower(Login)=$l;";
            check.Parameters.AddWithValue("$l", login.ToLower());
            if (Convert.ToInt64(check.ExecuteScalar()) > 0) return false;

            using var cmd = c.CreateCommand();
            cmd.CommandText = "INSERT INTO Users (Login,Password,FullName,Role) VALUES ($l,$p,$n,$r);";
            cmd.Parameters.AddWithValue("$l", login.ToLower());
            cmd.Parameters.AddWithValue("$p", password);
            cmd.Parameters.AddWithValue("$n", login);
            cmd.Parameters.AddWithValue("$r", role);
            cmd.ExecuteNonQuery();
            return true;
        }

        public List<User> GetAllStudents()
        {
            var list = new List<User>();
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT Id,Login,Password,FullName,Role FROM Users WHERE Role='student';";
            using var r = cmd.ExecuteReader();
            while (r.Read())
                list.Add(new User
                {
                    Id = r.GetInt32(0),
                    Login = r.GetString(1),
                    Password = r.GetString(2),
                    FullName = r.GetString(3),
                    Role = r.GetString(4)
                });
            return list;
        }

        public string GetStudentName(int id)
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT FullName FROM Users WHERE Id=$id;";
            cmd.Parameters.AddWithValue("$id", id);
            return cmd.ExecuteScalar()?.ToString() ?? "";
        }

        public int CreateTest(Test t)
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = @"INSERT INTO Tests (AuthorId,Title,Description,TimeLimitMinutes)
                                VALUES ($a,$t,$d,$m); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$a", t.AuthorId);
            cmd.Parameters.AddWithValue("$t", t.Title);
            cmd.Parameters.AddWithValue("$d", t.Description);
            cmd.Parameters.AddWithValue("$m", t.TimeLimitMinutes);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public void UpdateTest(Test t)
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = @"UPDATE Tests SET Title=$t, Description=$d, TimeLimitMinutes=$m WHERE Id=$id;";
            cmd.Parameters.AddWithValue("$t", t.Title);
            cmd.Parameters.AddWithValue("$d", t.Description);
            cmd.Parameters.AddWithValue("$m", t.TimeLimitMinutes);
            cmd.Parameters.AddWithValue("$id", t.Id);
            cmd.ExecuteNonQuery();
        }

        public List<Test> GetAllTests()
        {
            var list = new List<Test>();
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT Id,AuthorId,Title,Description,TimeLimitMinutes FROM Tests;";
            using var r = cmd.ExecuteReader();
            while (r.Read())
                list.Add(new Test
                {
                    Id = r.GetInt32(0),
                    AuthorId = r.GetInt32(1),
                    Title = r.GetString(2),
                    Description = r.IsDBNull(3) ? "" : r.GetString(3),
                    TimeLimitMinutes = r.GetInt32(4)
                });
            return list;
        }

        public void DeleteTest(int id)
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = @"
                DELETE FROM UserAnswers WHERE QuestionId IN (SELECT Id FROM Questions WHERE TestId=$id);
                DELETE FROM AnswerOptions WHERE QuestionId IN (SELECT Id FROM Questions WHERE TestId=$id);
                DELETE FROM Questions WHERE TestId=$id;
                DELETE FROM Attempts WHERE TestId=$id;
                DELETE FROM Tests WHERE Id=$id;";
            cmd.Parameters.AddWithValue("$id", id);
            cmd.ExecuteNonQuery();
            ResetAutoIncrement(c, "Tests");
            ResetAutoIncrement(c, "Questions");
            ResetAutoIncrement(c, "AnswerOptions");
            ResetAutoIncrement(c, "Attempts");
            ResetAutoIncrement(c, "UserAnswers");
        }
        private static void ResetAutoIncrement(SqliteConnection c, string tableName)
        {
            using var countCmd = c.CreateCommand();
            countCmd.CommandText = $"SELECT COUNT(*), IFNULL(MAX(Id), 0) FROM \"{tableName}\";";
            using var r = countCmd.ExecuteReader();
            r.Read();
            var count = r.GetInt64(0);
            var maxId = r.GetInt64(1);
            r.Close();

            using var seq = c.CreateCommand();
            if (count == 0)
            {
                seq.CommandText = "DELETE FROM sqlite_sequence WHERE name=$n;";
                seq.Parameters.AddWithValue("$n", tableName);
                seq.ExecuteNonQuery();
                return;
            }

            seq.CommandText = "UPDATE sqlite_sequence SET seq=$s WHERE name=$n;";
            seq.Parameters.AddWithValue("$s", maxId);
            seq.Parameters.AddWithValue("$n", tableName);
            if (seq.ExecuteNonQuery() == 0)
            {
                using var ins = c.CreateCommand();
                ins.CommandText = "INSERT INTO sqlite_sequence(name, seq) VALUES($n, $s);";
                ins.Parameters.AddWithValue("$n", tableName);
                ins.Parameters.AddWithValue("$s", maxId);
                ins.ExecuteNonQuery();
            }
        }

        //вопроы
        public int CreateQuestion(Question q)
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = @"INSERT INTO Questions (TestId,Text,Type,Points)
                                VALUES ($t,$x,$y,$p); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$t", q.TestId);
            cmd.Parameters.AddWithValue("$x", q.Text);
            cmd.Parameters.AddWithValue("$y", q.Type);
            cmd.Parameters.AddWithValue("$p", q.Points);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public List<Question> GetQuestionsByTest(int testId)
        {
            var list = new List<Question>();
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT Id,TestId,Text,Type,Points FROM Questions WHERE TestId=$t ORDER BY Id;";
            cmd.Parameters.AddWithValue("$t", testId);
            using var r = cmd.ExecuteReader();
            while (r.Read())
                list.Add(new Question
                {
                    Id = r.GetInt32(0),
                    TestId = r.GetInt32(1),
                    Text = r.GetString(2),
                    Type = r.GetString(3),
                    Points = r.GetInt32(4)
                });
            return list;
        }
        public void DeleteQuestion(int id)
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = @"
                DELETE FROM UserAnswers WHERE QuestionId=$id;
                DELETE FROM AnswerOptions WHERE QuestionId=$id;
                DELETE FROM Questions WHERE Id=$id;";
            cmd.Parameters.AddWithValue("$id", id);
            cmd.ExecuteNonQuery();
        }

        //ответы
        public void CreateAnswerOption(AnswerOption o)
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "INSERT INTO AnswerOptions (QuestionId,Text,IsCorrect) VALUES ($q,$t,$c);";
            cmd.Parameters.AddWithValue("$q", o.QuestionId);
            cmd.Parameters.AddWithValue("$t", o.Text);
            cmd.Parameters.AddWithValue("$c", o.IsCorrect ? 1 : 0);
            cmd.ExecuteNonQuery();
        }

        public List<AnswerOption> GetOptionsByQuestion(int qId)
        {
            var list = new List<AnswerOption>();
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT Id,QuestionId,Text,IsCorrect FROM AnswerOptions WHERE QuestionId=$q ORDER BY Id;";
            cmd.Parameters.AddWithValue("$q", qId);
            using var r = cmd.ExecuteReader();
            while (r.Read())
                list.Add(new AnswerOption
                {
                    Id = r.GetInt32(0),
                    QuestionId = r.GetInt32(1),
                    Text = r.GetString(2),
                    IsCorrect = r.GetInt32(3) == 1
                });
            return list;
        }

        public void DeleteAnswerOption(int id)
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "DELETE FROM AnswerOptions WHERE Id=$id;";
            cmd.Parameters.AddWithValue("$id", id);
            cmd.ExecuteNonQuery();
        }

        //попытки
        public int StartAttempt(int testId, int studentId)
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = @"INSERT INTO Attempts (TestId,StudentId,StartedAt)
                                VALUES ($t,$s,$d); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$t", testId);
            cmd.Parameters.AddWithValue("$s", studentId);
            cmd.Parameters.AddWithValue("$d", DateTime.Now.ToString("o"));
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public void FinishAttempt(int attemptId, int score, int maxScore)
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "UPDATE Attempts SET FinishedAt=$f,Score=$s,MaxScore=$m WHERE Id=$id;";
            cmd.Parameters.AddWithValue("$f", DateTime.Now.ToString("o"));
            cmd.Parameters.AddWithValue("$s", score);
            cmd.Parameters.AddWithValue("$m", maxScore);
            cmd.Parameters.AddWithValue("$id", attemptId);
            cmd.ExecuteNonQuery();
        }

        public List<Attempt> GetAttemptsByStudent(int studentId)
        {
            var list = new List<Attempt>();
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT Id,TestId,StudentId,StartedAt,FinishedAt,Score,MaxScore FROM Attempts WHERE StudentId=$s;";
            cmd.Parameters.AddWithValue("$s", studentId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(ReadAttempt(r));
            return list;
        }

        public List<Attempt> GetAllAttempts()
        {
            var list = new List<Attempt>();
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT Id,TestId,StudentId,StartedAt,FinishedAt,Score,MaxScore FROM Attempts;";
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(ReadAttempt(r));
            return list;
        }

        private static Attempt ReadAttempt(SqliteDataReader r) => new()
        {
            Id = r.GetInt32(0),
            TestId = r.GetInt32(1),
            StudentId = r.GetInt32(2),
            StartedAt = DateTime.Parse(r.GetString(3)),
            FinishedAt = r.IsDBNull(4) ? null : DateTime.Parse(r.GetString(4)),
            Score = r.GetInt32(5),
            MaxScore = r.GetInt32(6)
        };
        public void SaveUserAnswer(UserAnswer a)
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = @"INSERT INTO UserAnswers (AttemptId,QuestionId,Value,IsCorrect,EarnedPoints)
                                VALUES ($a,$q,$v,$i,$e);";
            cmd.Parameters.AddWithValue("$a", a.AttemptId);
            cmd.Parameters.AddWithValue("$q", a.QuestionId);
            cmd.Parameters.AddWithValue("$v", a.Value);
            cmd.Parameters.AddWithValue("$i", a.IsCorrect ? 1 : 0);
            cmd.Parameters.AddWithValue("$e", a.EarnedPoints);
            cmd.ExecuteNonQuery();
        }
    }
}