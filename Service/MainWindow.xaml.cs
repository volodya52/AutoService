using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;


namespace Service
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private string connectionString;
        private DispatcherTimer timer;
        private int currentClientId = 0;

        public MainWindow()
        {
            InitializeComponent();

            // ИНИЦИАЛИЗИРУЕМ БАЗУ ДАННЫХ ПЕРЕД ВСЕМ
            InitializeDatabase();

            connectionString = DatabaseHelper.ConnectionString;
            InitializeTimer();
            LoadAllData();

            // Показываем сообщение об успешной инициализации
            MessageBox.Show("База данных успешно инициализирована!",
                           "Готово",
                           MessageBoxButton.OK,
                           MessageBoxImage.Information);
        }

        private void InitializeTimer()
        {
            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += Timer_Tick;
            timer.Start();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            
        }

        private void InitializeDatabase()
        {
            try
            {
                // Проверяем, существует ли файл базы данных
                bool dbExists = File.Exists("autoservice.db");

                if (!dbExists)
                {
                    MessageBox.Show("Создаю новую базу данных...",
                                   "Инициализация",
                                   MessageBoxButton.OK,
                                   MessageBoxImage.Information);
                }

                // Используем наш DatabaseHelper
                DatabaseHelper.InitializeDatabase();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"КРИТИЧЕСКАЯ ОШИБКА при создании БД:\n{ex.Message}\n\n" +
                               "Программа не может работать без базы данных.",
                               "Ошибка",
                               MessageBoxButton.OK,
                               MessageBoxImage.Error);

                // Закрываем приложение при критической ошибке
                Application.Current.Shutdown();
            }
        }

        

        

       

        private void LoadAllData()
        {
            LoadClients();
            LoadCars();
            LoadOrders();
            LoadParts();
            LoadServices();
            LoadWorkers();
            LoadSuppliers();
            LoadManagers();
        }

        // ==================== CRUD ДЛЯ КЛИЕНТОВ ====================
        private void LoadClients()
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var command = new SqliteCommand("SELECT * FROM Клиенты ORDER BY Код_клиента", connection);

                    using (var reader = command.ExecuteReader())
                    {
                        var dt = new DataTable();
                        dt.Load(reader);
                        dgClients.ItemsSource = dt.DefaultView;
                        tbClientCount.Text = $"{dt.Rows.Count} записей";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки клиентов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAddClient_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ClientDialog();
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqliteCommand(
                            "INSERT INTO Клиенты (ФИО, Телефон) VALUES (@фио, @телефон)",
                            connection);
                        command.Parameters.AddWithValue("@фио", dialog.FIO);
                        command.Parameters.AddWithValue("@телефон", dialog.Phone);
                        command.ExecuteNonQuery();

                        LoadClients();
                        tbClientStatus.Text = "Клиент успешно добавлен";
                        
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка добавления клиента: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnEditClient_Click(object sender, RoutedEventArgs e)
        {
            if (dgClients.SelectedItem is not DataRowView row)
            {
                MessageBox.Show("Выберите клиента для редактирования", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new ClientDialog();
            dialog.FIO = row["ФИО"].ToString();
            dialog.Phone = row["Телефон"].ToString();

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqliteCommand(
                            "UPDATE Клиенты SET ФИО = @фио, Телефон = @телефон WHERE Код_клиента = @код",
                            connection);
                        command.Parameters.AddWithValue("@фио", dialog.FIO);
                        command.Parameters.AddWithValue("@телефон", dialog.Phone);
                        command.Parameters.AddWithValue("@код", row["Код_клиента"]);
                        command.ExecuteNonQuery();

                        LoadClients();
                        tbClientStatus.Text = "Клиент успешно обновлен";
                        
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка обновления клиента: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnDeleteClient_Click(object sender, RoutedEventArgs e)
        {
            if (dgClients.SelectedItem is not DataRowView row)
            {
                MessageBox.Show("Выберите клиента для удаления", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var clientName = row["ФИО"].ToString();

            if (MessageBox.Show($"Вы действительно хотите удалить клиента:\n{clientName}?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();

                        // Проверяем, есть ли у клиента автомобили
                        var checkCmd = new SqliteCommand(
                            "SELECT COUNT(*) FROM Автомобили WHERE Код_клиента = @код",
                            connection);
                        checkCmd.Parameters.AddWithValue("@код", row["Код_клиента"]);
                        var carCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (carCount > 0)
                        {
                            MessageBox.Show($"Нельзя удалить клиента! У него есть {carCount} автомобилей в базе.",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        var command = new SqliteCommand(
                            "DELETE FROM Клиенты WHERE Код_клиента = @код",
                            connection);
                        command.Parameters.AddWithValue("@код", row["Код_клиента"]);
                        command.ExecuteNonQuery();

                        LoadClients();
                        tbClientStatus.Text = "Клиент успешно удален";
                       
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления клиента: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnRefreshClients_Click(object sender, RoutedEventArgs e)
        {
            LoadClients();
            tbClientStatus.Text = "Список клиентов обновлен";
        }

        private void TxtSearchClient_TextChanged(object sender, TextChangedEventArgs e)
        {
            var searchText = txtSearchClient.Text.Trim();

            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var command = new SqliteCommand(
                        "SELECT * FROM Клиенты WHERE ФИО LIKE @search OR Телефон LIKE @search ORDER BY Код_клиента",
                        connection);
                    command.Parameters.AddWithValue("@search", $"%{searchText}%");

                    using (var reader = command.ExecuteReader())
                    {
                        var dt = new DataTable();
                        dt.Load(reader);
                        dgClients.ItemsSource = dt.DefaultView;
                        tbClientCount.Text = $"{dt.Rows.Count} записей";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка поиска: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DgClients_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgClients.SelectedItem is DataRowView row)
            {
                currentClientId = Convert.ToInt32(row["Код_клиента"]);
            }
        }

        // ==================== CRUD ДЛЯ АВТОМОБИЛЕЙ ====================
        private void LoadCars()
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var command = new SqliteCommand(@"
                        SELECT a.*, k.ФИО as Владелец 
                        FROM Автомобили a 
                        LEFT JOIN Клиенты k ON a.Код_клиента = k.Код_клиента 
                        ORDER BY a.Код_автомобиля",
                        connection);

                    using (var reader = command.ExecuteReader())
                    {
                        var dt = new DataTable();
                        dt.Load(reader);
                        dgCars.ItemsSource = dt.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки автомобилей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAddCar_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new CarDialog(connectionString);
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqliteCommand(
                            @"INSERT INTO Автомобили 
                            (Код_клиента, Государственный_номер, Марка, Модель, Год_выпуска, Пробег, Цвет) 
                            VALUES (@клиент, @номер, @марка, @модель, @год, @пробег, @цвет)",
                            connection);
                        command.Parameters.AddWithValue("@клиент", dialog.ClientId);
                        command.Parameters.AddWithValue("@номер", dialog.Number);
                        command.Parameters.AddWithValue("@марка", dialog.Brand);
                        command.Parameters.AddWithValue("@модель", dialog.Model);
                        command.Parameters.AddWithValue("@год", dialog.Year);
                        command.Parameters.AddWithValue("@пробег", dialog.Mileage);
                        command.Parameters.AddWithValue("@цвет", dialog.Color);
                        command.ExecuteNonQuery();

                        LoadCars();
                        tbCarStatus.Text = "Автомобиль успешно добавлен";
                        
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка добавления автомобиля: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnEditCar_Click(object sender, RoutedEventArgs e)
        {
            if (dgCars.SelectedItem is not DataRowView row)
            {
                MessageBox.Show("Выберите автомобиль для редактирования", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new CarDialog(connectionString);
            dialog.CarId = Convert.ToInt32(row["Код_автомобиля"]);
            dialog.ClientId = Convert.ToInt32(row["Код_клиента"]);
            dialog.Number = row["Государственный_номер"].ToString();
            dialog.Brand = row["Марка"].ToString();
            dialog.Model = row["Модель"].ToString();

            // Год выпуска - может быть NULL
            if (row["Год_выпуска"] != DBNull.Value)
            {
                dialog.Year = Convert.ToInt32(row["Год_выпуска"]);
            }
            else
            {
                dialog.Year = DateTime.Now.Year; // Значение по умолчанию
            }

            // Пробег - может быть NULL
            if (row["Пробег"] != DBNull.Value)
            {
                dialog.Mileage = Convert.ToInt32(row["Пробег"]);
            }
            else
            {
                dialog.Mileage = 0; // Значение по умолчанию
            }

            // Цвет - может быть NULL
            if (row["Цвет"] != DBNull.Value)
            {
                dialog.Color = row["Цвет"].ToString();
            }
            else
            {
                dialog.Color = string.Empty;
            }

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqliteCommand(
                            @"UPDATE Автомобили 
                    SET Код_клиента = @клиент, 
                        Государственный_номер = @номер, 
                        Марка = @марка, 
                        Модель = @модель, 
                        Год_выпуска = @год, 
                        Пробег = @пробег, 
                        Цвет = @цвет 
                    WHERE Код_автомобиля = @код",
                            connection);

                        command.Parameters.AddWithValue("@клиент", dialog.ClientId);
                        command.Parameters.AddWithValue("@номер", dialog.Number);
                        command.Parameters.AddWithValue("@марка", dialog.Brand);
                        command.Parameters.AddWithValue("@модель", dialog.Model);

                        // Год выпуска - передаем NULL если 0
                        if (dialog.Year > 0)
                        {
                            command.Parameters.AddWithValue("@год", dialog.Year);
                        }
                        else
                        {
                            command.Parameters.AddWithValue("@год", DBNull.Value);
                        }

                        // Пробег - передаем NULL если 0
                        if (dialog.Mileage > 0)
                        {
                            command.Parameters.AddWithValue("@пробег", dialog.Mileage);
                        }
                        else
                        {
                            command.Parameters.AddWithValue("@пробег", DBNull.Value);
                        }

                        // Цвет - передаем NULL если пустая строка
                        if (!string.IsNullOrWhiteSpace(dialog.Color))
                        {
                            command.Parameters.AddWithValue("@цвет", dialog.Color);
                        }
                        else
                        {
                            command.Parameters.AddWithValue("@цвет", DBNull.Value);
                        }

                        command.Parameters.AddWithValue("@код", dialog.CarId);
                        command.ExecuteNonQuery();

                        LoadCars();
                        tbCarStatus.Text = "Автомобиль успешно обновлен";

                        MessageBox.Show("Автомобиль успешно обновлен", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка обновления автомобиля: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnDeleteCar_Click(object sender, RoutedEventArgs e)
        {
            if (dgCars.SelectedItem is not DataRowView row)
            {
                MessageBox.Show("Выберите автомобиль для удаления", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var carInfo = $"{row["Марка"]} {row["Модель"]} ({row["Государственный_номер"]})";

            if (MessageBox.Show($"Вы действительно хотите удалить автомобиль:\n{carInfo}?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();

                        // Проверяем, есть ли заказы для этого автомобиля
                        var checkCmd = new SqliteCommand(
                            "SELECT COUNT(*) FROM НарядЗаказы WHERE Код_автомобиля = @код",
                            connection);
                        checkCmd.Parameters.AddWithValue("@код", row["Код_автомобиля"]);
                        var orderCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (orderCount > 0)
                        {
                            MessageBox.Show($"Нельзя удалить автомобиль! У него есть {orderCount} заказов в базе.",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        var command = new SqliteCommand(
                            "DELETE FROM Автомобили WHERE Код_автомобиля = @код",
                            connection);
                        command.Parameters.AddWithValue("@код", row["Код_автомобиля"]);
                        command.ExecuteNonQuery();

                        LoadCars();
                        tbCarStatus.Text = "Автомобиль успешно удален";
                        
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления автомобиля: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnRefreshCars_Click(object sender, RoutedEventArgs e)
        {
            LoadCars();
            tbCarStatus.Text = "Список автомобилей обновлен";
        }

        private void LoadOrders()
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();

                    // ПРОСТОЙ ЗАПРОС БЕЗ СЛОЖНЫХ JOIN
                    var command = new SqliteCommand(@"
                SELECT 
                    Номер_заказа,
                    Код_автомобиля,
                    Дата_начала_работ,
                    Дата_завершения,
                    Общая_стоимость,
                    Описание_проблемы,
                    Статус,
                    'Автомобиль ' || Код_автомобиля as Автомобиль
                FROM НарядЗаказы 
                WHERE Статус != 'Отменен' OR Статус IS NULL
                ORDER BY Дата_начала_работ DESC",
                        connection);

                    using (var reader = command.ExecuteReader())
                    {
                        var dt = new DataTable();
                        dt.Load(reader);
                        dgOrders.ItemsSource = dt.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                // Если ошибка "таблица не существует" - создаём её на лету
                if (ex.Message.Contains("no such table") || ex.Message.Contains("НарядЗаказы"))
                {
                    MessageBox.Show("Таблица заказов не найдена. Создаю таблицу...",
                                   "Информация",
                                   MessageBoxButton.OK,
                                   MessageBoxImage.Information);

                    CreateOrdersTable();
                    LoadOrders(); // Пытаемся загрузить снова
                }
                else
                {
                    MessageBox.Show($"Ошибка загрузки заказов: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void CreateOrdersTable()
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();

                    var command = new SqliteCommand(
                        @"CREATE TABLE IF NOT EXISTS НарядЗаказы (
                    Номер_заказа INTEGER PRIMARY KEY AUTOINCREMENT,
                    Код_автомобиля INTEGER NOT NULL,
                    Код_менеджера INTEGER NOT NULL,
                    Код_работника INTEGER NULL,
                    Дата_начала_работ DATE NULL,
                    Дата_завершения DATE NULL,
                    Общая_стоимость REAL DEFAULT 0,
                    Описание_проблемы TEXT NULL,
                    Код_услуги INTEGER NULL,
                    Код_запчасти INTEGER NULL,
                    Статус TEXT DEFAULT 'Активен'
                )",
                        connection);

                    command.ExecuteNonQuery();

                    // Добавляем тестовый заказ
                    var insertCmd = new SqliteCommand(
                        @"INSERT INTO НарядЗаказы 
                (Код_автомобиля, Код_менеджера, Дата_начала_работ, Описание_проблемы, Статус) 
                VALUES (1, 1, '2024-01-01', 'Тестовый заказ - создан автоматически', 'Активен')",
                        connection);

                    insertCmd.ExecuteNonQuery();

                    MessageBox.Show("Таблица 'НарядЗаказы' успешно создана!",
                                   "Успех",
                                   MessageBoxButton.OK,
                                   MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания таблицы: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAddOrder_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OrderDialog(connectionString);
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    // ПРОВЕРКА: убедимся, что значения не null
                    if (!dialog.CarId.HasValue || dialog.CarId.Value <= 0)
                    {
                        MessageBox.Show("Выберите автомобиль", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    if (!dialog.ManagerId.HasValue || dialog.ManagerId.Value <= 0)
                    {
                        MessageBox.Show("Выберите менеджера", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();

                        // ВАЖНО: явно указываем типы параметров
                        var command = new SqliteCommand(
                            @"INSERT INTO НарядЗаказы 
                    (Код_автомобиля, Код_менеджера, Код_работника, Дата_начала_работ, Описание_проблемы, Статус) 
                    VALUES (@авто, @менеджер, @работник, @дата, @проблема, 'Активен')",
                            connection);

                        // Автомобиль - обязательное поле
                        command.Parameters.Add(new SqliteParameter("@авто", SqliteType.Integer)
                        {
                            Value = dialog.CarId.Value
                        });

                        // Менеджер - обязательное поле
                        command.Parameters.Add(new SqliteParameter("@менеджер", SqliteType.Integer)
                        {
                            Value = dialog.ManagerId.Value
                        });

                        // Работник - необязательное поле
                        if (dialog.WorkerId.HasValue && dialog.WorkerId.Value > 0)
                        {
                            command.Parameters.Add(new SqliteParameter("@работник", SqliteType.Integer)
                            {
                                Value = dialog.WorkerId.Value
                            });
                        }
                        else
                        {
                            command.Parameters.Add(new SqliteParameter("@работник", SqliteType.Integer)
                            {
                                Value = DBNull.Value
                            });
                        }

                        // Дата
                        command.Parameters.Add(new SqliteParameter("@дата", SqliteType.Text)
                        {
                            Value = DateTime.Today.ToString("yyyy-MM-dd")
                        });

                        // Описание проблемы
                        command.Parameters.Add(new SqliteParameter("@проблема", SqliteType.Text)
                        {
                            Value = dialog.Problem ?? string.Empty
                        });

                        command.ExecuteNonQuery();

                        LoadOrders();
                        MessageBox.Show("Заказ успешно создан", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка создания заказа: {ex.Message}\n\nПодробности: {ex.InnerException?.Message}",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnCompleteOrder_Click(object sender, RoutedEventArgs e)
        {
            if (dgOrders.SelectedItem is not DataRowView row)
            {
                MessageBox.Show("Выберите заказ для завершения", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var orderId = Convert.ToInt32(row["Номер_заказа"]);
            var problem = row["Описание_проблемы"].ToString();

            var dialog = new CompleteOrderDialog(connectionString);
            dialog.Problem = problem;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqliteCommand(
                            @"UPDATE НарядЗаказы 
                            SET Дата_завершения = @дата, 
                                Общая_стоимость = @стоимость,
                                Код_услуги = @услуга,
                                Код_запчасти = @запчасть,
                                Статус = 'Завершен'
                            WHERE Номер_заказа = @номер",
                            connection);
                        command.Parameters.AddWithValue("@дата", dialog.CompletionDate.ToString("yyyy-MM-dd"));
                        command.Parameters.AddWithValue("@стоимость", dialog.TotalCost);
                        command.Parameters.AddWithValue("@услуга", dialog.ServiceId > 0 ? (object)dialog.ServiceId : DBNull.Value);
                        command.Parameters.AddWithValue("@запчасть", dialog.PartId > 0 ? (object)dialog.PartId : DBNull.Value);
                        command.Parameters.AddWithValue("@номер", orderId);
                        command.ExecuteNonQuery();

                        // Если использовалась запчасть, уменьшаем количество на складе
                        if (dialog.PartId > 0 && dialog.PartQuantity > 0)
                        {
                            var updatePartCmd = new SqliteCommand(
                                "UPDATE Запчасти SET Количество_на_складе = Количество_на_складе - @количество WHERE Код_запчасти = @код",
                                connection);
                            updatePartCmd.Parameters.AddWithValue("@количество", dialog.PartQuantity);
                            updatePartCmd.Parameters.AddWithValue("@код", dialog.PartId);
                            updatePartCmd.ExecuteNonQuery();
                        }

                        LoadOrders();
                        LoadParts(); // Обновляем список запчастей
                       
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка завершения заказа: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnCancelOrder_Click(object sender, RoutedEventArgs e)
        {
            if (dgOrders.SelectedItem is not DataRowView row)
            {
                MessageBox.Show("Выберите заказ для отмены", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var orderId = Convert.ToInt32(row["Номер_заказа"]);
            var problem = row["Описание_проблемы"].ToString();

            if (MessageBox.Show($"Отменить заказ №{orderId}?\nПроблема: {problem}",
                "Подтверждение отмены",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqliteCommand(
                            "UPDATE НарядЗаказы SET Статус = 'Отменен' WHERE Номер_заказа = @номер",
                            connection);
                        command.Parameters.AddWithValue("@номер", orderId);
                        command.ExecuteNonQuery();

                        LoadOrders();
                        
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка отмены заказа: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnRefreshOrders_Click(object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }

        private void RbOrdersFilter_Checked(object sender, RoutedEventArgs e)
        {
            // ВАЖНО: проверяем, что контролы инициализированы
            if (rbActiveOrders == null || rbCompletedOrders == null || rbAllOrders == null)
            {
                // Если контролы ещё не готовы, выходим
                return;
            }

            try
            {
                string whereClause = "";

                if (rbActiveOrders.IsChecked == true)
                {
                    whereClause = "WHERE (Статус = 'Активен' OR Статус IS NULL) AND (Дата_завершения IS NULL OR Дата_завершения = '')";
                }
                else if (rbCompletedOrders.IsChecked == true)
                {
                    whereClause = "WHERE Статус = 'Завершен' AND Дата_завершения IS NOT NULL";
                }
                else // rbAllOrders
                {
                    whereClause = "WHERE Статус != 'Отменен' OR Статус IS NULL";
                }

                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();

                    var command = new SqliteCommand(
                        $@"SELECT 
                    Номер_заказа,
                    Код_автомобиля,
                    Дата_начала_работ,
                    Дата_завершения,
                    Общая_стоимость,
                    Описание_проблемы,
                    Статус,
                    'Автомобиль ' || Код_автомобиля as Автомобиль
                FROM НарядЗаказы 
                {whereClause}
                ORDER BY Дата_начала_работ DESC",
                        connection);

                    using (var reader = command.ExecuteReader())
                    {
                        var dt = new DataTable();
                        dt.Load(reader);
                        dgOrders.ItemsSource = dt.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                // Если таблицы нет, просто показываем пустую таблицу
                if (ex.Message.Contains("no such table"))
                {
                    dgOrders.ItemsSource = null;
                    MessageBox.Show("Таблица заказов пуста. Создайте первый заказ.",
                                   "Информация",
                                   MessageBoxButton.OK,
                                   MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show($"Ошибка фильтрации: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void LoadManagers()
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var command = new SqliteCommand(
                        "SELECT * FROM Менеджеры ORDER BY Код_менеджера",
                        connection);

                    using (var reader = command.ExecuteReader())
                    {
                        var dt = new DataTable();
                        dt.Load(reader);
                        dgManagers.ItemsSource = dt.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки менеджеров: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAddManager_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ManagerDialog();
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqliteCommand(
                            @"INSERT INTO Менеджеры 
                    (ФИО, Телефон, Электронная_почта, Дата_приема_на_работу) 
                    VALUES (@фио, @телефон, @email, @дата_приема)",
                            connection);

                        command.Parameters.AddWithValue("@фио", dialog.FIO);
                        command.Parameters.AddWithValue("@телефон", dialog.Phone);
                        command.Parameters.AddWithValue("@email",
                            string.IsNullOrWhiteSpace(dialog.Email) ? DBNull.Value : (object)dialog.Email);
                        command.Parameters.AddWithValue("@дата_приема",
                            dialog.HireDate?.ToString("yyyy-MM-dd") ?? DateTime.Today.ToString("yyyy-MM-dd"));

                        command.ExecuteNonQuery();

                        LoadManagers();
                        tbManagerStatus.Text = "Менеджер успешно добавлен";

                        // Обновляем OrderDialog, если он открыт
                        MessageBox.Show("Менеджер успешно добавлен", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка добавления менеджера: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnEditManager_Click(object sender, RoutedEventArgs e)
        {
            if (dgManagers.SelectedItem is not DataRowView row)
            {
                MessageBox.Show("Выберите менеджера для редактирования", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new ManagerDialog();

            // Прямая проверка без вспомогательных методов
            dialog.ManagerId = row["Код_менеджера"] != DBNull.Value ? Convert.ToInt64(row["Код_менеджера"]) : 0;
            dialog.FIO = row["ФИО"] != DBNull.Value ? row["ФИО"].ToString() : "";
            dialog.Phone = row["Телефон"] != DBNull.Value ? row["Телефон"].ToString() : "";
            dialog.Email = row["Электронная_почта"] != DBNull.Value ? row["Электронная_почта"].ToString() : "";

            if (row["Дата_приема_на_работу"] != DBNull.Value &&
                DateTime.TryParse(row["Дата_приема_на_работу"].ToString(), out DateTime hireDate))
            {
                dialog.HireDate = hireDate;
            }
            else
            {
                dialog.HireDate = DateTime.Today;
            }

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqliteCommand(
                            @"UPDATE Менеджеры 
                    SET ФИО = @фио, 
                        Телефон = @телефон, 
                        Электронная_почта = @email,
                        Дата_приема_на_работу = @дата_приема
                    WHERE Код_менеджера = @код",
                            connection);

                        command.Parameters.AddWithValue("@фио", dialog.FIO);
                        command.Parameters.AddWithValue("@телефон", dialog.Phone);
                        command.Parameters.AddWithValue("@email",
                            string.IsNullOrWhiteSpace(dialog.Email) ? DBNull.Value : (object)dialog.Email);
                        command.Parameters.AddWithValue("@дата_приема",
                            dialog.HireDate?.ToString("yyyy-MM-dd") ?? DateTime.Today.ToString("yyyy-MM-dd"));
                        command.Parameters.AddWithValue("@код", dialog.ManagerId);

                        command.ExecuteNonQuery();

                        LoadManagers();
                        tbManagerStatus.Text = "Менеджер успешно обновлен";

                        MessageBox.Show("Менеджер успешно обновлен", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка обновления менеджера: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnDeleteManager_Click(object sender, RoutedEventArgs e)
        {
            if (dgManagers.SelectedItem is not DataRowView row)
            {
                MessageBox.Show("Выберите менеджера для удаления", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var managerName = row["ФИО"].ToString();

            if (MessageBox.Show($"Вы действительно хотите удалить менеджера:\n{managerName}?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();

                        // Проверяем, используется ли менеджер в заказах
                        var checkCmd = new SqliteCommand(
                            "SELECT COUNT(*) FROM НарядЗаказы WHERE Код_менеджера = @код",
                            connection);
                        checkCmd.Parameters.AddWithValue("@код", row["Код_менеджера"]);
                        var orderCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (orderCount > 0)
                        {
                            MessageBox.Show($"Нельзя удалить менеджера! Он используется в {orderCount} заказах.",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        var command = new SqliteCommand(
                            "DELETE FROM Менеджеры WHERE Код_менеджера = @код",
                            connection);
                        command.Parameters.AddWithValue("@код", row["Код_менеджера"]);
                        command.ExecuteNonQuery();

                        LoadManagers();
                        tbManagerStatus.Text = "Менеджер успешно удален";

                        MessageBox.Show("Менеджер успешно удален", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления менеджера: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnRefreshManagers_Click(object sender, RoutedEventArgs e)
        {
            LoadManagers();
            tbManagerStatus.Text = "Список менеджеров обновлен";
        }

        // ==================== CRUD ДЛЯ ЗАПЧАСТЕЙ ====================
        private void LoadParts()
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var command = new SqliteCommand(@"
                        SELECT z.*, p.Название_компании as Поставщик 
                        FROM Запчасти z 
                        LEFT JOIN Поставщики p ON z.Код_поставщика = p.Код_поставщика 
                        ORDER BY z.Код_запчасти",
                        connection);

                    using (var reader = command.ExecuteReader())
                    {
                        var dt = new DataTable();
                        dt.Load(reader);
                        dgParts.ItemsSource = dt.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки запчастей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAddPart_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new PartDialog(connectionString);
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqliteCommand(
                            @"INSERT INTO Запчасти 
                    (Наименование_запчасти, Описание, Цена, Количество_на_складе, Код_поставщика) 
                    VALUES (@название, @описание, @цена, @количество, @поставщик)",
                            connection);

                        // ИЗМЕНИТЕ dialog.Name на dialog.PartName
                        command.Parameters.AddWithValue("@название", dialog.PartName);
                        command.Parameters.AddWithValue("@описание", dialog.Description);
                        command.Parameters.AddWithValue("@цена", dialog.Price);
                        command.Parameters.AddWithValue("@количество", dialog.Quantity);
                        command.Parameters.AddWithValue("@поставщик", dialog.SupplierId > 0 ? (object)dialog.SupplierId : DBNull.Value);
                        command.ExecuteNonQuery();

                        LoadParts();
                        MessageBox.Show("Запчасть успешно добавлена", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка добавления запчасти: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnEditPart_Click(object sender, RoutedEventArgs e)
        {
            if (dgParts.SelectedItem is not DataRowView row)
            {
                MessageBox.Show("Выберите запчасть для редактирования", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new PartDialog(connectionString);
            dialog.PartId = Convert.ToInt32(row["Код_запчасти"]);

            // ИЗМЕНИТЕ row["Наименование_запчасти"] на dialog.PartName
            dialog.PartName = row["Наименование_запчасти"].ToString();

            dialog.Description = row["Описание"].ToString();
            dialog.Price = Convert.ToDecimal(row["Цена"]);
            dialog.Quantity = Convert.ToInt32(row["Количество_на_складе"]);
            dialog.SupplierId = row["Код_поставщика"] != DBNull.Value ? Convert.ToInt32(row["Код_поставщика"]) : 0;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqliteCommand(
                            @"UPDATE Запчасти 
                    SET Наименование_запчасти = @название, 
                        Описание = @описание, 
                        Цена = @цена, 
                        Количество_на_складе = @количество,
                        Код_поставщика = @поставщик
                    WHERE Код_запчасти = @код",
                            connection);

                        // ИЗМЕНИТЕ dialog.Name на dialog.PartName
                        command.Parameters.AddWithValue("@название", dialog.PartName);
                        command.Parameters.AddWithValue("@описание", dialog.Description);
                        command.Parameters.AddWithValue("@цена", dialog.Price);
                        command.Parameters.AddWithValue("@количество", dialog.Quantity);
                        command.Parameters.AddWithValue("@поставщик", dialog.SupplierId > 0 ? (object)dialog.SupplierId : DBNull.Value);
                        command.Parameters.AddWithValue("@код", dialog.PartId);
                        command.ExecuteNonQuery();

                        LoadParts();
                        MessageBox.Show("Запчасть успешно обновлена", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка обновления запчасти: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnDeletePart_Click(object sender, RoutedEventArgs e)
        {
            if (dgParts.SelectedItem is not DataRowView row)
            {
                MessageBox.Show("Выберите запчасть для удаления", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var partName = row["Наименование_запчасти"].ToString();

            if (MessageBox.Show($"Вы действительно хотите удалить запчасть:\n{partName}?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();

                        // Проверяем, используется ли запчасть в заказах
                        var checkCmd = new SqliteCommand(
                            "SELECT COUNT(*) FROM НарядЗаказы WHERE Код_запчасти = @код",
                            connection);
                        checkCmd.Parameters.AddWithValue("@код", row["Код_запчасти"]);
                        var orderCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (orderCount > 0)
                        {
                            MessageBox.Show($"Нельзя удалить запчасть! Она используется в {orderCount} заказах.",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        var command = new SqliteCommand(
                            "DELETE FROM Запчасти WHERE Код_запчасти = @код",
                            connection);
                        command.Parameters.AddWithValue("@код", row["Код_запчасти"]);
                        command.ExecuteNonQuery();

                        LoadParts();
                       
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления запчасти: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnRefreshParts_Click(object sender, RoutedEventArgs e)
        {
            LoadParts();
        }

        private void BtnShowLowStock_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtLowStock.Text, out int threshold))
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqliteCommand(@"
                            SELECT z.*, p.Название_компании as Поставщик 
                            FROM Запчасти z 
                            LEFT JOIN Поставщики p ON z.Код_поставщика = p.Код_поставщика 
                            WHERE z.Количество_на_складе <= @порог
                            ORDER BY z.Количество_на_складе",
                            connection);
                        command.Parameters.AddWithValue("@порог", threshold);

                        using (var reader = command.ExecuteReader())
                        {
                            var dt = new DataTable();
                            dt.Load(reader);
                            dgParts.ItemsSource = dt.DefaultView;
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка фильтрации: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // ==================== CRUD ДЛЯ УСЛУГ ====================
        private void LoadServices()
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var command = new SqliteCommand(@"
                        SELECT u.*, r.ФИО as Работник 
                        FROM Услуги u 
                        LEFT JOIN Работники r ON u.Код_работника = r.Код_работника 
                        ORDER BY u.Код_услуги",
                        connection);

                    using (var reader = command.ExecuteReader())
                    {
                        var dt = new DataTable();
                        dt.Load(reader);
                        dgServices.ItemsSource = dt.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки услуг: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAddService_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new ServiceDialog(connectionString);
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqliteCommand(
                            @"INSERT INTO Услуги 
                    (Наименование_услуги, Описание, Цена, Норма_часов, Код_работника) 
                    VALUES (@название, @описание, @цена, @часы, @работник)",
                            connection);

                        // ИЗМЕНЕНИЕ: используйте dialog.ServiceName вместо dialog.Name
                        command.Parameters.AddWithValue("@название", dialog.ServiceName);
                        command.Parameters.AddWithValue("@описание", dialog.Description);
                        command.Parameters.AddWithValue("@цена", dialog.Price);
                        command.Parameters.AddWithValue("@часы", dialog.Hours);
                        command.Parameters.AddWithValue("@работник",
                            dialog.WorkerId > 0 ? (object)dialog.WorkerId : DBNull.Value);

                        command.ExecuteNonQuery();

                        LoadServices();
                        MessageBox.Show("Услуга успешно добавлена", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка добавления услуги: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnEditService_Click(object sender, RoutedEventArgs e)
        {
            if (dgServices.SelectedItem is not DataRowView row)
            {
                MessageBox.Show("Выберите услугу для редактирования", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new ServiceDialog(connectionString);
            dialog.ServiceId = Convert.ToInt32(row["Код_услуги"]);

            // ИЗМЕНЕНИЕ: используйте ServiceName вместо Name
            dialog.ServiceName = row["Наименование_услуги"].ToString();

            dialog.Description = row["Описание"].ToString();
            dialog.Price = Convert.ToDecimal(row["Цена"]);
            dialog.Hours = Convert.ToDecimal(row["Норма_часов"]);
            dialog.WorkerId = row["Код_работника"] != DBNull.Value ?
                Convert.ToInt32(row["Код_работника"]) : 0;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqliteCommand(
                            @"UPDATE Услуги 
                    SET Наименование_услуги = @название, 
                        Описание = @описание, 
                        Цена = @цена, 
                        Норма_часов = @часы,
                        Код_работника = @работник
                    WHERE Код_услуги = @код",
                            connection);

                        // ИЗМЕНЕНИЕ: используйте dialog.ServiceName вместо dialog.Name
                        command.Parameters.AddWithValue("@название", dialog.ServiceName);
                        command.Parameters.AddWithValue("@описание", dialog.Description);
                        command.Parameters.AddWithValue("@цена", dialog.Price);
                        command.Parameters.AddWithValue("@часы", dialog.Hours);
                        command.Parameters.AddWithValue("@работник",
                            dialog.WorkerId > 0 ? (object)dialog.WorkerId : DBNull.Value);
                        command.Parameters.AddWithValue("@код", dialog.ServiceId);

                        command.ExecuteNonQuery();

                        LoadServices();
                        MessageBox.Show("Услуга успешно обновлена", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка обновления услуги: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnDeleteService_Click(object sender, RoutedEventArgs e)
        {
            if (dgServices.SelectedItem is not DataRowView row)
            {
                MessageBox.Show("Выберите услугу для удаления", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var serviceName = row["Наименование_услуги"].ToString();

            if (MessageBox.Show($"Вы действительно хотите удалить услугу:\n{serviceName}?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();

                        // Проверяем, используется ли услуга в заказах
                        var checkCmd = new SqliteCommand(
                            "SELECT COUNT(*) FROM НарядЗаказы WHERE Код_услуги = @код",
                            connection);
                        checkCmd.Parameters.AddWithValue("@код", row["Код_услуги"]);
                        var orderCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (orderCount > 0)
                        {
                            MessageBox.Show($"Нельзя удалить услугу! Она используется в {orderCount} заказах.",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        var command = new SqliteCommand(
                            "DELETE FROM Услуги WHERE Код_услуги = @код",
                            connection);
                        command.Parameters.AddWithValue("@код", row["Код_услуги"]);
                        command.ExecuteNonQuery();

                        LoadServices();
                        
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления услуги: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnRefreshServices_Click(object sender, RoutedEventArgs e)
        {
            LoadServices();
        }

        // ==================== CRUD ДЛЯ СОТРУДНИКОВ ====================
        private void LoadWorkers()
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var command = new SqliteCommand(
                        "SELECT * FROM Работники ORDER BY Код_работника",
                        connection);

                    using (var reader = command.ExecuteReader())
                    {
                        var dt = new DataTable();
                        dt.Load(reader);
                        dgWorkers.ItemsSource = dt.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки сотрудников: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAddWorker_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new WorkerDialog();
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqliteCommand(
                            @"INSERT INTO Работники 
                    (ФИО, Должность, Телефон, Дата_рождения, Дата_приема_на_работу, Оклад) 
                    VALUES (@фио, @должность, @телефон, @дата_рождения, @дата_приема, @оклад)",
                            connection);

                        command.Parameters.AddWithValue("@фио", dialog.FIO);
                        command.Parameters.AddWithValue("@должность", dialog.Position);
                        command.Parameters.AddWithValue("@телефон", dialog.Phone);

                        // Исправлено: передаем дату рождения (может быть null)
                        if (dialog.BirthDate.HasValue)
                        {
                            command.Parameters.AddWithValue("@дата_рождения", dialog.BirthDate.Value.ToString("yyyy-MM-dd"));
                        }
                        else
                        {
                            command.Parameters.AddWithValue("@дата_рождения", DBNull.Value);
                        }

                        // Исправлено: передаем дату приема (используем текущую дату по умолчанию)
                        if (dialog.HireDate.HasValue)
                        {
                            command.Parameters.AddWithValue("@дата_приема", dialog.HireDate.Value.ToString("yyyy-MM-dd"));
                        }
                        else
                        {
                            command.Parameters.AddWithValue("@дата_приема", DateTime.Today.ToString("yyyy-MM-dd"));
                        }

                        command.Parameters.AddWithValue("@оклад", dialog.Salary);

                        command.ExecuteNonQuery();

                        LoadWorkers();
                        MessageBox.Show("Сотрудник успешно добавлен", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка добавления сотрудника: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnEditWorker_Click(object sender, RoutedEventArgs e)
        {
            if (dgWorkers.SelectedItem is not DataRowView row)
            {
                MessageBox.Show("Выберите сотрудника для редактирования", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new WorkerDialog();
            dialog.WorkerId = Convert.ToInt32(row["Код_работника"]);
            dialog.FIO = row["ФИО"].ToString();
            dialog.Position = row["Должность"].ToString();
            dialog.Phone = row["Телефон"].ToString();

            // Исправлено: преобразование даты рождения
            if (row["Дата_рождения"] != DBNull.Value && !string.IsNullOrEmpty(row["Дата_рождения"].ToString()))
            {
                dialog.BirthDate = Convert.ToDateTime(row["Дата_рождения"]);
            }

            // Исправлено: преобразование даты приема
            if (row["Дата_приема_на_работу"] != DBNull.Value && !string.IsNullOrEmpty(row["Дата_приема_на_работу"].ToString()))
            {
                dialog.HireDate = Convert.ToDateTime(row["Дата_приема_на_работу"]);
            }

            dialog.Salary = Convert.ToDecimal(row["Оклад"]);

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqliteCommand(
                            @"UPDATE Работники 
                    SET ФИО = @фио, 
                        Должность = @должность, 
                        Телефон = @телефон, 
                        Дата_рождения = @дата_рождения,
                        Дата_приема_на_работу = @дата_приема,
                        Оклад = @оклад
                    WHERE Код_работника = @код",
                            connection);

                        command.Parameters.AddWithValue("@фио", dialog.FIO);
                        command.Parameters.AddWithValue("@должность", dialog.Position);
                        command.Parameters.AddWithValue("@телефон", dialog.Phone);

                        // Дата рождения (может быть null)
                        if (dialog.BirthDate.HasValue)
                        {
                            command.Parameters.AddWithValue("@дата_рождения", dialog.BirthDate.Value.ToString("yyyy-MM-dd"));
                        }
                        else
                        {
                            command.Parameters.AddWithValue("@дата_рождения", DBNull.Value);
                        }

                        // Дата приема (может быть null)
                        if (dialog.HireDate.HasValue)
                        {
                            command.Parameters.AddWithValue("@дата_приема", dialog.HireDate.Value.ToString("yyyy-MM-dd"));
                        }
                        else
                        {
                            command.Parameters.AddWithValue("@дата_приема", DBNull.Value);
                        }

                        command.Parameters.AddWithValue("@оклад", dialog.Salary);
                        command.Parameters.AddWithValue("@код", dialog.WorkerId);

                        command.ExecuteNonQuery();

                        LoadWorkers();
                        MessageBox.Show("Сотрудник успешно обновлен", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка обновления сотрудника: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnDeleteWorker_Click(object sender, RoutedEventArgs e)
        {
            if (dgWorkers.SelectedItem is not DataRowView row)
            {
                MessageBox.Show("Выберите сотрудника для удаления", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var workerName = row["ФИО"].ToString();

            if (MessageBox.Show($"Вы действительно хотите удалить сотрудника:\n{workerName}?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();

                        // Проверяем, связан ли сотрудник с услугами
                        var checkCmd = new SqliteCommand(
                            "SELECT COUNT(*) FROM Услуги WHERE Код_работника = @код",
                            connection);
                        checkCmd.Parameters.AddWithValue("@код", row["Код_работника"]);
                        var serviceCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (serviceCount > 0)
                        {
                            MessageBox.Show($"Нельзя удалить сотрудника! Он связан с {serviceCount} услугами.",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        var command = new SqliteCommand(
                            "DELETE FROM Работники WHERE Код_работника = @код",
                            connection);
                        command.Parameters.AddWithValue("@код", row["Код_работника"]);
                        command.ExecuteNonQuery();

                        LoadWorkers();
                        
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления сотрудника: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnRefreshWorkers_Click(object sender, RoutedEventArgs e)
        {
            LoadWorkers();
        }

        // ==================== ОТЧЕТЫ ====================
        private void BtnGenerateReport_Click(object sender, RoutedEventArgs e)
        {
            var fromDate = dpFrom.SelectedDate ?? new DateTime(2025, 1, 1);
            var toDate = dpTo.SelectedDate ?? new DateTime(2026, 12, 31);

            try
            {
                string query = "";

                if (rbOrdersReport.IsChecked == true)
                {
                    query = @"
                        SELECT 
                            n.Номер_заказа,
                            n.Дата_начала_работ as 'Дата начала',
                            n.Дата_завершения as 'Дата завершения',
                            n.Общая_стоимость as 'Стоимость',
                            n.Описание_проблемы as 'Проблема',
                            a.Государственный_номер as 'Гос. номер',
                            a.Марка,
                            a.Модель,
                            k.ФИО as 'Клиент',
                            n.Статус
                        FROM НарядЗаказы n
                        LEFT JOIN Автомобили a ON n.Код_автомобиля = a.Код_автомобиля
                        LEFT JOIN Клиенты k ON a.Код_клиента = k.Код_клиента
                        WHERE n.Дата_начала_работ BETWEEN @from AND @to
                        ORDER BY n.Дата_начала_работ DESC";
                }
                else if (rbClientsReport.IsChecked == true)
                {
                    query = @"
                        SELECT 
                            k.Код_клиента as 'Код',
                            k.ФИО,
                            k.Телефон,
                            COUNT(a.Код_автомобиля) as 'Кол-во авто',
                            COUNT(n.Номер_заказа) as 'Кол-во заказов',
                            SUM(n.Общая_стоимость) as 'Общая сумма'
                        FROM Клиенты k
                        LEFT JOIN Автомобили a ON k.Код_клиента = a.Код_клиента
                        LEFT JOIN НарядЗаказы n ON a.Код_автомобиля = n.Код_автомобиля
                            AND n.Дата_начала_работ BETWEEN @from AND @to
                        GROUP BY k.Код_клиента, k.ФИО, k.Телефон
                        ORDER BY k.ФИО";
                }
                else if (rbCarsReport.IsChecked == true)
                {
                    query = @"
                        SELECT 
                            a.Код_автомобиля as 'Код',
                            a.Государственный_номер as 'Гос. номер',
                            a.Марка,
                            a.Модель,
                            a.Год_выпуска as 'Год',
                            a.Пробег,
                            a.Цвет,
                            k.ФИО as 'Владелец',
                            COUNT(n.Номер_заказа) as 'Кол-во заказов',
                            SUM(n.Общая_стоимость) as 'Общая сумма'
                        FROM Автомобили a
                        LEFT JOIN Клиенты k ON a.Код_клиента = k.Код_клиента
                        LEFT JOIN НарядЗаказы n ON a.Код_автомобиля = n.Код_автомобиля
                            AND n.Дата_начала_работ BETWEEN @from AND @to
                        GROUP BY a.Код_автомобиля, a.Государственный_номер, a.Марка, a.Модель, 
                                 a.Год_выпуска, a.Пробег, a.Цвет, k.ФИО
                        ORDER BY a.Марка, a.Модель";
                }
                else if (rbPartsReport.IsChecked == true)
                {
                    query = @"
                        SELECT 
                            z.Код_запчасти as 'Код',
                            z.Наименование_запчасти as 'Наименование',
                            z.Цена,
                            z.Количество_на_складе as 'На складе',
                            p.Название_компании as 'Поставщик',
                            COUNT(n.Номер_заказа) as 'Использовано в заказах'
                        FROM Запчасти z
                        LEFT JOIN Поставщики p ON z.Код_поставщика = p.Код_поставщика
                        LEFT JOIN НарядЗаказы n ON z.Код_запчасти = n.Код_запчасти
                            AND n.Дата_начала_работ BETWEEN @from AND @to
                        GROUP BY z.Код_запчасти, z.Наименование_запчасти, z.Цена, 
                                 z.Количество_на_складе, p.Название_компании
                        ORDER BY z.Наименование_запчасти";
                }

                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var command = new SqliteCommand(query, connection);
                    command.Parameters.AddWithValue("@from", fromDate.ToString("yyyy-MM-dd"));
                    command.Parameters.AddWithValue("@to", toDate.ToString("yyyy-MM-dd"));

                    using (var reader = command.ExecuteReader())
                    {
                        var dt = new DataTable();
                        dt.Load(reader);
                        dgReport.ItemsSource = dt.DefaultView;
                       
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчета: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnRevenueReport_Click(object sender, RoutedEventArgs e)
        {
            var fromDate = dpFrom.SelectedDate ?? new DateTime(2025, 1, 1);
            var toDate = dpTo.SelectedDate ?? new DateTime(2026, 12, 31);

            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var command = new SqliteCommand(@"
                        SELECT 
                            strftime('%Y-%m', Дата_начала_работ) as 'Месяц',
                            COUNT(*) as 'Кол-во заказов',
                            SUM(Общая_стоимость) as 'Выручка',
                            AVG(Общая_стоимость) as 'Средний чек'
                        FROM НарядЗаказы
                        WHERE Дата_начала_работ BETWEEN @from AND @to
                            AND Статус = 'Завершен'
                        GROUP BY strftime('%Y-%m', Дата_начала_работ)
                        ORDER BY strftime('%Y-%m', Дата_начала_работ) DESC",
                        connection);
                    command.Parameters.AddWithValue("@from", fromDate.ToString("yyyy-MM-dd"));
                    command.Parameters.AddWithValue("@to", toDate.ToString("yyyy-MM-dd"));

                    using (var reader = command.ExecuteReader())
                    {
                        var dt = new DataTable();
                        dt.Load(reader);
                        dgReport.ItemsSource = dt.DefaultView;
                        
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчета: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadSuppliers()
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var command = new SqliteCommand(
                        "SELECT * FROM Поставщики ORDER BY Код_поставщика",
                        connection);

                    using (var reader = command.ExecuteReader())
                    {
                        var dt = new DataTable();
                        dt.Load(reader);
                        dgSuppliers.ItemsSource = dt.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки поставщиков: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAddSupplier_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SupplierDialog();
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqliteCommand(
                            @"INSERT INTO Поставщики 
                    (Название_компании, Контактный_телефон, Электронная_почта, Адрес) 
                    VALUES (@название, @телефон, @email, @адрес)",
                            connection);

                        command.Parameters.AddWithValue("@название", dialog.CompanyName);
                        command.Parameters.AddWithValue("@телефон", dialog.Phone);
                        command.Parameters.AddWithValue("@email",
                            string.IsNullOrWhiteSpace(dialog.Email) ? DBNull.Value : (object)dialog.Email);
                        command.Parameters.AddWithValue("@адрес",
                            string.IsNullOrWhiteSpace(dialog.Address) ? DBNull.Value : (object)dialog.Address);

                        command.ExecuteNonQuery();

                        LoadSuppliers();
                        tbSupplierStatus.Text = "Поставщик успешно добавлен";

                        MessageBox.Show("Поставщик успешно добавлен", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка добавления поставщика: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnEditSupplier_Click(object sender, RoutedEventArgs e)
        {
            if (dgSuppliers.SelectedItem is not DataRowView row)
            {
                MessageBox.Show("Выберите поставщика для редактирования", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new SupplierDialog();
            dialog.SupplierId = Convert.ToInt32(row["Код_поставщика"]);
            dialog.CompanyName = row["Название_компании"].ToString();
            dialog.Phone = row["Контактный_телефон"].ToString();
            dialog.Email = row["Электронная_почта"].ToString();
            dialog.Address = row["Адрес"].ToString();

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();
                        var command = new SqliteCommand(
                            @"UPDATE Поставщики 
                    SET Название_компании = @название, 
                        Контактный_телефон = @телефон, 
                        Электронная_почта = @email,
                        Адрес = @адрес
                    WHERE Код_поставщика = @код",
                            connection);

                        command.Parameters.AddWithValue("@название", dialog.CompanyName);
                        command.Parameters.AddWithValue("@телефон", dialog.Phone);
                        command.Parameters.AddWithValue("@email",
                            string.IsNullOrWhiteSpace(dialog.Email) ? DBNull.Value : (object)dialog.Email);
                        command.Parameters.AddWithValue("@адрес",
                            string.IsNullOrWhiteSpace(dialog.Address) ? DBNull.Value : (object)dialog.Address);
                        command.Parameters.AddWithValue("@код", dialog.SupplierId);

                        command.ExecuteNonQuery();

                        LoadSuppliers();
                        tbSupplierStatus.Text = "Поставщик успешно обновлен";

                        MessageBox.Show("Поставщик успешно обновлен", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка обновления поставщика: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnDeleteSupplier_Click(object sender, RoutedEventArgs e)
        {
            if (dgSuppliers.SelectedItem is not DataRowView row)
            {
                MessageBox.Show("Выберите поставщика для удаления", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var supplierName = row["Название_компании"].ToString();

            if (MessageBox.Show($"Вы действительно хотите удалить поставщика:\n{supplierName}?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    using (var connection = new SqliteConnection(connectionString))
                    {
                        connection.Open();

                        // Проверяем, используется ли поставщик в запчастях
                        var checkCmd = new SqliteCommand(
                            "SELECT COUNT(*) FROM Запчасти WHERE Код_поставщика = @код",
                            connection);
                        checkCmd.Parameters.AddWithValue("@код", row["Код_поставщика"]);
                        var partsCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (partsCount > 0)
                        {
                            MessageBox.Show($"Нельзя удалить поставщика! Он связан с {partsCount} запчастями.",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        var command = new SqliteCommand(
                            "DELETE FROM Поставщики WHERE Код_поставщика = @код",
                            connection);
                        command.Parameters.AddWithValue("@код", row["Код_поставщика"]);
                        command.ExecuteNonQuery();

                        LoadSuppliers();
                        tbSupplierStatus.Text = "Поставщик успешно удален";

                        MessageBox.Show("Поставщик успешно удален", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления поставщика: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnRefreshSuppliers_Click(object sender, RoutedEventArgs e)
        {
            LoadSuppliers();
            tbSupplierStatus.Text = "Список поставщиков обновлен";
        }

        private void BtnPopularServices_Click(object sender, RoutedEventArgs e)
        {
            var fromDate = dpFrom.SelectedDate ?? new DateTime(2025, 1, 1);
            var toDate = dpTo.SelectedDate ?? new DateTime(2026, 12, 31);

            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var command = new SqliteCommand(@"
                        SELECT 
                            u.Наименование_услуги as 'Услуга',
                            COUNT(n.Номер_заказа) as 'Кол-во заказов',
                            SUM(n.Общая_стоимость) as 'Общая выручка',
                            AVG(n.Общая_стоимость) as 'Средняя стоимость'
                        FROM Услуги u
                        LEFT JOIN НарядЗаказы n ON u.Код_услуги = n.Код_услуги
                            AND n.Дата_начала_работ BETWEEN @from AND @to
                            AND n.Статус = 'Завершен'
                        GROUP BY u.Код_услуги, u.Наименование_услуги
                        HAVING COUNT(n.Номер_заказа) > 0
                        ORDER BY COUNT(n.Номер_заказа) DESC",
                        connection);
                    command.Parameters.AddWithValue("@from", fromDate.ToString("yyyy-MM-dd"));
                    command.Parameters.AddWithValue("@to", toDate.ToString("yyyy-MM-dd"));

                    using (var reader = command.ExecuteReader())
                    {
                        var dt = new DataTable();
                        dt.Load(reader);
                        dgReport.ItemsSource = dt.DefaultView;
                        
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчета: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RbReportType_Checked(object sender, RoutedEventArgs e)
        {
            // Пустой обработчик, требуется только для привязки в XAML
        }


    }
}
    
