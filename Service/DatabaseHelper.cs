using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Service
{
    public static class DatabaseHelper
    {
        public static string ConnectionString = "Data Source=autoservice.db";

        public static void InitializeDatabase()
        {
            try
            {
                // Создаём подключение
                using (var connection = new SqliteConnection(ConnectionString))
                {
                    connection.Open();

                    // Отключаем foreign keys на время создания таблиц
                    ExecuteNonQuery(connection, "PRAGMA foreign_keys = OFF");

                    // 1. Клиенты
                    ExecuteNonQuery(connection,
                        @"CREATE TABLE IF NOT EXISTS Клиенты (
                            Код_клиента INTEGER PRIMARY KEY AUTOINCREMENT,
                            ФИО TEXT NOT NULL,
                            Телефон TEXT NOT NULL
                        )");

                    // 2. Менеджеры
                    ExecuteNonQuery(connection,
                        @"CREATE TABLE IF NOT EXISTS Менеджеры (
                            Код_менеджера INTEGER PRIMARY KEY AUTOINCREMENT,
                            ФИО TEXT NOT NULL,
                            Телефон TEXT NULL,
                            Электронная_почта TEXT NULL,
                            Дата_приема_на_работу DATE DEFAULT CURRENT_DATE
                        )");

                    // 3. Работники
                    ExecuteNonQuery(connection,
                        @"CREATE TABLE IF NOT EXISTS Работники (
                            Код_работника INTEGER PRIMARY KEY AUTOINCREMENT,
                            ФИО TEXT NOT NULL,
                            Должность TEXT NOT NULL,
                            Телефон TEXT NULL,
                            Дата_рождения DATE NULL,
                            Дата_приема_на_работу DATE DEFAULT CURRENT_DATE,
                            Оклад REAL NULL
                        )");

                    // 4. Поставщики
                    ExecuteNonQuery(connection,
                        @"CREATE TABLE IF NOT EXISTS Поставщики (
                            Код_поставщика INTEGER PRIMARY KEY AUTOINCREMENT,
                            Название_компании TEXT NOT NULL,
                            Контактный_телефон TEXT NOT NULL,
                            Электронная_почта TEXT NULL,
                            Адрес TEXT NULL
                        )");

                    // 5. Автомобили
                    ExecuteNonQuery(connection,
                        @"CREATE TABLE IF NOT EXISTS Автомобили (
                            Код_автомобиля INTEGER PRIMARY KEY AUTOINCREMENT,
                            Код_клиента INTEGER NOT NULL,
                            Государственный_номер TEXT NOT NULL UNIQUE,
                            Марка TEXT NOT NULL,
                            Модель TEXT NOT NULL,
                            Год_выпуска INTEGER NULL,
                            VIN_номер TEXT NULL,
                            Пробег INTEGER NULL,
                            Цвет TEXT NULL
                        )");

                    // 6. Запчасти
                    ExecuteNonQuery(connection,
                        @"CREATE TABLE IF NOT EXISTS Запчасти (
                            Код_запчасти INTEGER PRIMARY KEY AUTOINCREMENT,
                            Наименование_запчасти TEXT NOT NULL,
                            Описание TEXT NULL,
                            Цена REAL NOT NULL,
                            Количество_на_складе INTEGER DEFAULT 0,
                            Код_поставщика INTEGER NULL
                        )");

                    // 7. Услуги
                    ExecuteNonQuery(connection,
                        @"CREATE TABLE IF NOT EXISTS Услуги (
                            Код_услуги INTEGER PRIMARY KEY AUTOINCREMENT,
                            Наименование_услуги TEXT NOT NULL,
                            Описание TEXT NULL,
                            Цена REAL NOT NULL,
                            Норма_часов REAL NULL,
                            Код_работника INTEGER NULL
                        )");

                    // 8. НарядЗаказы - СОЗДАЁМ БЕЗ FOREIGN KEYS для начала
                    ExecuteNonQuery(connection,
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
                        )");

                    // Включаем foreign keys обратно
                    ExecuteNonQuery(connection, "PRAGMA foreign_keys = ON");

                    // Проверяем, нужно ли добавлять тестовые данные
                    CheckAndInsertTestData(connection);
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка инициализации базы данных: {ex.Message}");
            }
        }

        private static void ExecuteNonQuery(SqliteConnection connection, string sql)
        {
            using (var command = new SqliteCommand(sql, connection))
            {
                command.ExecuteNonQuery();
            }
        }

        private static void CheckAndInsertTestData(SqliteConnection connection)
        {
            // Простая проверка - если нет клиентов, значит база пустая
            var checkCmd = new SqliteCommand("SELECT COUNT(*) FROM Клиенты", connection);
            var count = Convert.ToInt64(checkCmd.ExecuteScalar());
            var checkSuppliersCmd = new SqliteCommand("SELECT COUNT(*) FROM Поставщики", connection);
            var suppliersCount = Convert.ToInt64(checkSuppliersCmd.ExecuteScalar());

            if (suppliersCount == 0)
            {
                var insertCmd = new SqliteCommand(
                    @"INSERT INTO Поставщики (Название_компании, Контактный_телефон) VALUES 
        ('АвтоДеталь', '+79161234567'),
        ('ЗапчастиРУС', '+79031234568'),
        ('АВТОКОМ', '+79261234569')",
                    connection);
                insertCmd.ExecuteNonQuery();
            }

            if (count == 0)
            {
                // Вставляем ТОЛЬКО основные тестовые данные без связей
                ExecuteNonQuery(connection,
                    @"INSERT INTO Клиенты (ФИО, Телефон) VALUES 
                      ('Смирнов Дмитрий Владимирович', '+79165554433'),
                      ('Кузнецова Ольга Ивановна', '+79166665544')");

                ExecuteNonQuery(connection,
                    @"INSERT INTO Менеджеры (ФИО, Телефон) VALUES 
                      ('Иванов Иван Иванович', '+79161112233')");

                ExecuteNonQuery(connection,
                    @"INSERT INTO Работники (ФИО, Должность, Оклад) VALUES 
                      ('Соколов Андрей Викторович', 'Механик', 55000)");

                ExecuteNonQuery(connection,
                    @"INSERT INTO Автомобили (Код_клиента, Государственный_номер, Марка, Модель) VALUES 
                      (1, 'А123ВС777', 'Toyota', 'Camry'),
                      (2, 'В456ОР178', 'Volkswagen', 'Tiguan')");

                ExecuteNonQuery(connection,
                    @"INSERT INTO НарядЗаказы (Код_автомобиля, Код_менеджера, Дата_начала_работ, Описание_проблемы) VALUES 
                      (1, 1, '2024-03-15', 'Тестовый заказ 1'),
                      (2, 1, '2024-03-16', 'Тестовый заказ 2')");
                ExecuteNonQuery(connection,
    @"INSERT INTO Менеджеры (ФИО, Телефон, Электронная_почта, Дата_приема_на_работу) VALUES 
    ('Иванов Иван Иванович', '+79161112233', 'ivanov@avtoservice.ru', '2024-01-15'),
    ('Петрова Анна Сергеевна', '+79162223344', 'petrova@avtoservice.ru', '2024-06-20'),
    ('Сидоров Алексей Петрович', '+79163334455', 'sidorov@avtoservice.ru', '2025-01-10')");
            }
        }

    }
}
