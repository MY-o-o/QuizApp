using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace QuizApp
{
    public class QuizApp
    {
        private static readonly string DatabaseFile = "quiz.db";
        private static readonly string UserDataFolder = "user_data";
        private User CurrentUser;

        private void Pause()
        {
            Console.WriteLine("Press any key to continue...");
            Console.ReadKey();
        }

        public void Run()
        {
            InitializeDatabase();
            InitializeUserDataFolder();
            Console.WriteLine("Welcome to the Quiz App!");

            while (true)
            {
                Pause();
                Console.Clear();

                Console.Write("1. Login\t\t2. Register\n3. Exit\nEnter your choice: ");
                string choice = Console.ReadLine().Trim();
                Console.Clear();

                switch (choice)
                {
                    case "1":
                        Login();
                        break;
                    case "2":
                        Register();
                        break;
                    case "3":
                        Console.WriteLine("Goodbye!");
                        return;
                    default:
                        Console.WriteLine("Invalid choice. Try again.");
                        break;
                }

                if (CurrentUser != null)
                {
                    MainMenu().Wait();
                }
            }
        }

        private void InitializeDatabase()
        {
            if (!File.Exists(DatabaseFile))
            {
                SQLiteConnection.CreateFile(DatabaseFile);
                using (var connection = new SQLiteConnection($"Data Source={DatabaseFile};Version=3;"))
                {
                    connection.Open();
                    string createTableQuery = @"CREATE TABLE Users (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Username TEXT UNIQUE,
                        Password TEXT,
                        BirthDate TEXT
                    );";
                    using (var command = new SQLiteCommand(createTableQuery, connection))
                    {
                        command.ExecuteNonQuery();
                    }
                }
            }
        }

        private void InitializeUserDataFolder()
        {
            if (!Directory.Exists(UserDataFolder))
            {
                Directory.CreateDirectory(UserDataFolder);
            }
        }

        private void Register()
        {
            Console.Write("Enter username: ");
            string username = Console.ReadLine().Trim();
            Console.Clear();

            Console.Write("Enter password: ");
            string password = Console.ReadLine().Trim();
            Console.Clear();

            Console.Write("Enter birth date (yyyy-MM-dd): ");
            string birthDate = Console.ReadLine().Trim();
            Console.Clear();

            if (!DateTime.TryParseExact(birthDate, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out DateTime parsedBirthDate))
            {
                Console.WriteLine("Invalid date format. Please use yyyy-MM-dd.");
                return;
            }

            using (var connection = new SQLiteConnection($"Data Source={DatabaseFile};Version=3;"))
            {
                connection.Open();
                string checkUserQuery = "SELECT COUNT(*) FROM Users WHERE Username = @Username";
                using (var checkCommand = new SQLiteCommand(checkUserQuery, connection))
                {
                    checkCommand.Parameters.AddWithValue("@Username", username);
                    int userExists = Convert.ToInt32(checkCommand.ExecuteScalar());

                    if (userExists > 0)
                    {
                        Console.WriteLine("Username already exists.");
                        return;
                    }
                }

                string insertUserQuery = "INSERT INTO Users (Username, Password, BirthDate) VALUES (@Username, @Password, @BirthDate)";
                using (var insertCommand = new SQLiteCommand(insertUserQuery, connection))
                {
                    insertCommand.Parameters.AddWithValue("@Username", username);
                    insertCommand.Parameters.AddWithValue("@Password", password);
                    insertCommand.Parameters.AddWithValue("@BirthDate", birthDate);
                    insertCommand.ExecuteNonQuery();
                    Console.WriteLine("Registration successful!");
                }
            }
        }

        private void Login()
        {
            Console.Write("Enter username: ");
            string username = Console.ReadLine().Trim();
            Console.Clear();

            Console.Write("Enter password: ");
            string password = Console.ReadLine().Trim();
            Console.Clear();

            using (var connection = new SQLiteConnection($"Data Source={DatabaseFile};Version=3;"))
            {
                connection.Open();
                string query = "SELECT * FROM Users WHERE Username = @Username AND Password = @Password";
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Username", username);
                    command.Parameters.AddWithValue("@Password", password);
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            CurrentUser = new User
                            {
                                Login = reader["Username"].ToString(),
                                Password = reader["Password"].ToString(),
                                BirthDate = DateTime.Parse(reader["BirthDate"].ToString())
                            };
                            Console.WriteLine($"Welcome, {CurrentUser.Login}!");
                        }
                        else
                        {
                            Console.WriteLine("Invalid username or password.");
                        }
                    }
                }
            }
        }

        private async Task MainMenu()
        {
            while (true)
            {
                Pause();
                Console.Clear();

                Console.WriteLine("1. Start a new quiz      2. View results");
                Console.WriteLine("3. Profile               4. Logout");
                Console.Write("Enter your choice: ");
                string choice = Console.ReadLine().Trim();
                Console.Clear();

                switch (choice)
                {
                    case "1":
                        await StartQuiz();
                        break;
                    case "2":
                        ViewResults();
                        break;
                    case "3":
                        Profile();
                        break;
                    case "4":
                        CurrentUser = null;
                        Console.WriteLine("You have logged out.");
                        return;
                    default:
                        Console.WriteLine("Invalid choice. Try again.");
                        break;
                }
            }
        }

        private async Task StartQuiz()
        {
            Console.Write("Enter the number of questions (max 50): ");
            if (!int.TryParse(Console.ReadLine().Trim(), out int amount) || amount <= 0 || amount > 50)
            {
                Console.WriteLine("Invalid number of questions.");
                return;
            }
            Console.Clear();

            Console.WriteLine("Choose category:                             any - Any Category");
            Console.WriteLine("9 - General Knowledge                        10 - Entertainment: Books");
            Console.WriteLine("11 - Entertainment: Film                     12 - Entertainment: Music");
            Console.WriteLine("13 - Entertainment: Musicals & Theatres      14 - Entertainment: Television");
            Console.WriteLine("15 - Entertainment: Video Games              16 - Entertainment: Board Games");
            Console.WriteLine("17 - Science & Nature                        18 - Science: Computers");
            Console.WriteLine("19 - Science: Mathematics                    20 - Mythology");
            Console.WriteLine("21 - Sports                                  22 - Geography");
            Console.WriteLine("23 - History                                 24 - Politics");
            Console.WriteLine("25 - Art                                     26 - Celebrities");
            Console.WriteLine("27 - Animals                                 28 - Vehicles");
            Console.WriteLine("29 - Entertainment: Comics                   30 - Science: Gadgets");
            Console.WriteLine("31 - Entertainment: Japanese Anime & Manga   32 - Entertainment: Cartoon & Animations");
            Console.Write("Enter your choice: ");
            string category = Console.ReadLine().Trim().ToLower();
            Console.Clear();
            if (category == "any" || (int.TryParse(category, out int categoryNumber) && categoryNumber >= 9 && categoryNumber <= 32)) { }
            else
            {
                Console.WriteLine("Invalid category input.");
                return;
            }

            Console.Write("Choose difficulty (easy, medium, hard or any): ");
            string difficulty = Console.ReadLine().Trim().ToLower();
            Console.Clear();
            if (difficulty != "easy" && difficulty != "medium" && difficulty != "hard" && difficulty != "any")
            {
                Console.WriteLine("Invalid difficulty input.");
                return;
            }

            Console.Write("Choose type (multiple, boolean or any): ");
            string type = Console.ReadLine().Trim().ToLower();
            Console.Clear();
            if (type != "multiple" && type != "boolean" && type != "any")
            {
                Console.WriteLine("Invalid type input.");
                return;
            }


            try
            {
                var questions = await FetchQuestions(amount, category, difficulty, type);

                int correctAnswers = 0;
                List<string> answers;

                foreach (var question in questions)
                {
                    Console.WriteLine($"Question: {HttpUtility.HtmlDecode(question.QuestionText)}");
                    answers = new List<string>(question.IncorrectAnswers) { question.CorrectAnswer };
                    answers.Sort();

                    for (int i = 0; i < answers.Count; i++)
                    {
                        Console.WriteLine($"{i + 1}. {HttpUtility.HtmlDecode(answers[i])}");
                    }

                    Console.Write("Your answer (number): ");
                    if (int.TryParse(Console.ReadLine().Trim(), out int userAnswer) &&
                        userAnswer > 0 && userAnswer <= answers.Count &&
                        answers[userAnswer - 1] == question.CorrectAnswer)
                    {
                        correctAnswers++;
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.Write("Correct!");
                        Console.ResetColor();
                    }
                    else
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.Write("Incorrect!");
                        Console.ResetColor();
                    }
                    Console.WriteLine($" The right answer is '{HttpUtility.HtmlDecode(question.CorrectAnswer)}'.");
                    Pause();
                    Console.Clear();
                }

                Console.WriteLine($"You answered {correctAnswers} out of {amount} questions correctly.");
                SaveResultsToFile(correctAnswers, amount, category, difficulty, type);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
        }

        private async Task<List<Question>> FetchQuestions(int amount, string category, string difficulty, string type)
        {
            string apiUrl = $"https://opentdb.com/api.php?amount={amount}";
            if (category != "any") { apiUrl += $"&category={category}"; }
            if (difficulty != "any") { apiUrl += $"&difficulty={difficulty}"; }
            if (type != "any") { apiUrl += $"&type={type}"; }

            using (var client = new HttpClient())
            {
                HttpResponseMessage response = await client.GetAsync(apiUrl);

                if (response.IsSuccessStatusCode)
                {
                    string jsonResponse = await response.Content.ReadAsStringAsync();
                    ApiResponse apiResponse = JsonConvert.DeserializeObject<ApiResponse>(jsonResponse);
                    return apiResponse?.Results;
                }
                else
                {
                    throw new Exception($"API error: {response.StatusCode}");
                }
            }
        }

        private void ViewResults()
        {
            string fileName = Path.Combine(UserDataFolder, $"{CurrentUser.Login}_results.txt");
            if (File.Exists(fileName))
            {
                string results = File.ReadAllText(fileName);
                Console.WriteLine("Your results:\n" + results);
            }
            else
            {
                Console.WriteLine("No results found.");
            }
        }

        private void SaveResultsToFile(int correctAnswers, int totalQuestions, string category, string difficulty, string type)
        {
            string fileName = Path.Combine(UserDataFolder, $"{CurrentUser.Login}_results.txt");
            string categoryName = category == "any" ? "Any Category" : ((Categories)int.Parse(category)).ToString();
            string result = $"{DateTime.Now}: {correctAnswers}/{totalQuestions} correct answers. Category: '{categoryName}' Difficulty: '{difficulty}' Type: '{type}'\n";
            File.AppendAllText(fileName, result);
        }

        private void Profile()
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine($"Name: {CurrentUser.Login}");
                Console.Write("Password: ");
                Console.ForegroundColor = ConsoleColor.Blue;
                Console.WriteLine(CurrentUser.Password);
                Console.ResetColor();
                Console.WriteLine($"Date of birth: {CurrentUser.BirthDate:yyyy-MM-dd}\n");

                Console.WriteLine("1. Change password");
                Console.WriteLine("2. Change date of birth");
                Console.WriteLine("3. Back to main menu");
                Console.Write("Choose an option: ");

                string choice = Console.ReadLine().Trim();
                Console.Clear();

                switch (choice)
                {
                    case "1":
                        ChangePassword();
                        Pause();
                        break;
                    case "2":
                        ChangeBirthDate();
                        Pause();
                        break;
                    case "3":
                        Console.WriteLine("Returning to the main menu.");
                        return;
                    default:
                        Console.WriteLine("Invalid choice. Try again.");
                        Pause();
                        break;
                }
            }
        }

        private void ChangePassword()
        {
            Console.Write("Enter your current password: ");
            string currentPassword = Console.ReadLine().Trim();
            Console.Clear();

            if (currentPassword != CurrentUser.Password)
            {
                Console.WriteLine("Incorrect current password.");
                return;
            }

            Console.Write("Enter new password: ");
            string newPassword = Console.ReadLine().Trim();
            Console.Clear();

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                Console.WriteLine("Password cannot be empty.");
                return;
            }

            using (var connection = new SQLiteConnection($"Data Source={DatabaseFile};Version=3;"))
            {
                connection.Open();
                string updatePasswordQuery = "UPDATE Users SET Password = @NewPassword WHERE Username = @Username";
                using (var command = new SQLiteCommand(updatePasswordQuery, connection))
                {
                    command.Parameters.AddWithValue("@NewPassword", newPassword);
                    command.Parameters.AddWithValue("@Username", CurrentUser.Login);
                    command.ExecuteNonQuery();
                }
            }

            CurrentUser.Password = newPassword;
            Console.WriteLine("Password updated successfully.");
        }

        private void ChangeBirthDate()
        {
            Console.Write("Enter new birth date (yyyy-MM-dd): ");
            string newBirthDate = Console.ReadLine().Trim();
            Console.Clear();

            if (!DateTime.TryParseExact(newBirthDate, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out DateTime parsedDate))
            {
                Console.WriteLine("Invalid date format.");
                return;
            }

            using (var connection = new SQLiteConnection($"Data Source={DatabaseFile};Version=3;"))
            {
                connection.Open();
                string updateBirthDateQuery = "UPDATE Users SET BirthDate = @NewBirthDate WHERE Username = @Username";
                using (var command = new SQLiteCommand(updateBirthDateQuery, connection))
                {
                    command.Parameters.AddWithValue("@NewBirthDate", parsedDate.ToString("yyyy-MM-dd"));
                    command.Parameters.AddWithValue("@Username", CurrentUser.Login);
                    command.ExecuteNonQuery();
                }
            }

            CurrentUser.BirthDate = parsedDate;
            Console.WriteLine("Birth date updated successfully.");
        }
    }
}
