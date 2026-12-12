using System.Data;
using Microsoft.Data.Sqlite;

namespace TourismAdoNet;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

internal sealed class MainForm : Form
{
    private readonly string _databasePath = Path.Combine(AppContext.BaseDirectory, "tourism.db");
    private readonly DataGridView _grid = new();
    private readonly TextBox _name = new();
    private readonly TextBox _email = new();
    private readonly TextBox _phone = new();
    private readonly NumericUpDown _maxPrice = new();
    private readonly Label _status = new();
    private readonly Panel _clientEditor = new();
    private long? _selectedClientId;
    private bool _loading;
    private string _currentView = "clients";

    public MainForm()
    {
        Text = "Практична робота 3.1 (5) — ADO.NET та SQLite";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(920, 600);
        Size = new Size(1180, 760);
        Font = new Font("Segoe UI", 10F);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(12) };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var title = new Label
        {
            Text = "Туристична агенція — робота з базою даних через ADO.NET",
            AutoSize = true,
            Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            Padding = new Padding(0, 0, 0, 8)
        };
        root.Controls.Add(title, 0, 0);

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = false, WrapContents = true, Padding = new Padding(0, 4, 0, 4) };
        toolbar.Controls.Add(MakeButton("Клієнти (CRUD)", (_, _) => LoadClients()));
        toolbar.Controls.Add(MakeButton("Тури (JOIN)", (_, _) => LoadJoinedTours()));
        toolbar.Controls.Add(new Label { Text = "Макс. ціна:", AutoSize = true, Margin = new Padding(10, 11, 2, 0) });
        _maxPrice.Minimum = 0;
        _maxPrice.Maximum = 1000000;
        _maxPrice.Increment = 500;
        _maxPrice.Value = 10000;
        _maxPrice.Width = 110;
        toolbar.Controls.Add(_maxPrice);
        toolbar.Controls.Add(MakeButton("Фільтр турів", (_, _) => LoadFilteredTours()));
        toolbar.Controls.Add(MakeButton("Агрегати бронювань", (_, _) => LoadBookingStats()));
        root.Controls.Add(toolbar, 0, 1);

        _clientEditor.Dock = DockStyle.Fill;
        _clientEditor.Padding = new Padding(0, 3, 0, 3);
        _clientEditor.Controls.Add(new Label { Text = "ПІБ", AutoSize = true, Location = new Point(0, 10) });
        _name.SetBounds(48, 6, 235, 30);
        _clientEditor.Controls.Add(_name);
        _clientEditor.Controls.Add(new Label { Text = "Email", AutoSize = true, Location = new Point(300, 10) });
        _email.SetBounds(355, 6, 250, 30);
        _clientEditor.Controls.Add(_email);
        _clientEditor.Controls.Add(new Label { Text = "Телефон", AutoSize = true, Location = new Point(620, 10) });
        _phone.SetBounds(695, 6, 165, 30);
        _clientEditor.Controls.Add(_phone);
        var actions = new FlowLayoutPanel { Location = new Point(0, 49), Size = new Size(900, 40), WrapContents = false };
        actions.Controls.Add(MakeButton("Додати", AddClient));
        actions.Controls.Add(MakeButton("Зберегти зміни", UpdateClient));
        actions.Controls.Add(MakeButton("Видалити вибраного", DeleteClient));
        actions.Controls.Add(MakeButton("Очистити форму", (_, _) => ClearEditor()));
        _clientEditor.Controls.Add(actions);
        root.Controls.Add(_clientEditor, 0, 2);

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.RowHeadersVisible = false;
        _grid.BackgroundColor = Color.White;
        _grid.SelectionChanged += GridSelectionChanged;
        root.Controls.Add(_grid, 0, 3);

        _status.AutoSize = true;
        _status.Padding = new Padding(0, 8, 0, 0);
        root.Controls.Add(_status, 0, 4);
        Controls.Add(root);

        LoadClients();
    }

    private static Button MakeButton(string text, EventHandler handler)
    {
        var button = new Button { Text = text, AutoSize = true, Height = 34, Margin = new Padding(3, 3, 7, 3), Padding = new Padding(8, 0, 8, 0) };
        button.Click += handler;
        return button;
    }

    private SqliteConnection OpenConnection()
    {
        var builder = new SqliteConnectionStringBuilder { DataSource = _databasePath, ForeignKeys = true, Pooling = false };
        var connection = new SqliteConnection(builder.ToString());
        connection.Open();
        return connection;
    }

    private void ShowQuery(string sql, Action<SqliteCommand>? bind = null, string view = "query")
    {
        try
        {
            using var connection = OpenConnection();
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            bind?.Invoke(command);
            using var reader = command.ExecuteReader();
            var table = new DataTable();
            table.Load(reader);
            _loading = true;
            _grid.DataSource = table;
            _loading = false;
            _currentView = view;
            _clientEditor.Visible = view == "clients";
            ClearEditor();
            _status.Text = $"Підключення: активне | Рядків у результаті: {table.Rows.Count} | База: tourism.db";
        }
        catch (Exception ex)
        {
            _loading = false;
            _status.Text = "Помилка виконання запиту.";
            MessageBox.Show(this, ex.Message, "Помилка бази даних", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LoadClients() => ShowQuery(
        "SELECT client_id AS ID, full_name AS ПІБ, email AS Email, phone AS Телефон FROM clients ORDER BY client_id;",
        view: "clients");

    private void LoadJoinedTours() => ShowQuery(
        "SELECT t.tour_id AS ID, t.tour_name AS Тур, c.country_name AS Країна, h.city AS Місто, h.hotel_name AS Готель, t.start_date AS Початок, t.price_per_person AS Ціна FROM tours t JOIN hotels h ON h.hotel_id=t.hotel_id JOIN countries c ON c.country_id=h.country_id ORDER BY t.start_date;",
        view: "join");

    private void LoadFilteredTours() => ShowQuery(
        "SELECT t.tour_id AS ID, t.tour_name AS Тур, c.country_name AS Країна, t.start_date AS Початок, t.price_per_person AS Ціна FROM tours t JOIN hotels h ON h.hotel_id=t.hotel_id JOIN countries c ON c.country_id=h.country_id WHERE t.price_per_person <= $maxPrice ORDER BY t.price_per_person, t.start_date;",
        cmd => cmd.Parameters.AddWithValue("$maxPrice", _maxPrice.Value), "filter");

    private void LoadBookingStats() => ShowQuery(
        "SELECT t.tour_name AS Тур, COUNT(DISTINCT b.booking_id) AS Бронювань, COALESCE(SUM(p.amount), 0) AS Сплачено FROM tours t LEFT JOIN bookings b ON b.tour_id=t.tour_id LEFT JOIN payments p ON p.booking_id=b.booking_id GROUP BY t.tour_id, t.tour_name ORDER BY Сплачено DESC, t.tour_name;",
        view: "aggregate");

    private void GridSelectionChanged(object? sender, EventArgs e)
    {
        if (_loading || _currentView != "clients" || _grid.CurrentRow?.DataBoundItem is not DataRowView row)
            return;
        _selectedClientId = Convert.ToInt64(row["ID"]);
        _name.Text = Convert.ToString(row["ПІБ"]) ?? "";
        _email.Text = Convert.ToString(row["Email"]) ?? "";
        _phone.Text = Convert.ToString(row["Телефон"]) ?? "";
    }

    private bool ValidateClient()
    {
        if (string.IsNullOrWhiteSpace(_name.Text) || string.IsNullOrWhiteSpace(_email.Text) || string.IsNullOrWhiteSpace(_phone.Text))
        {
            _status.Text = "Заповніть ПІБ, email і телефон.";
            return false;
        }
        if (!_email.Text.Contains('@'))
        {
            _status.Text = "Перевірте формат email.";
            return false;
        }
        return true;
    }

    private void AddClient(object? sender, EventArgs e)
    {
        if (!ValidateClient()) return;
        ExecuteClientChange(
            "INSERT INTO clients(full_name,email,phone) VALUES($name,$email,$phone);",
            "Клієнта додано.");
    }

    private void UpdateClient(object? sender, EventArgs e)
    {
        if (_selectedClientId is null) { _status.Text = "Виберіть клієнта у таблиці."; return; }
        if (!ValidateClient()) return;
        ExecuteClientChange(
            "UPDATE clients SET full_name=$name,email=$email,phone=$phone WHERE client_id=$id;",
            "Дані клієнта оновлено.", includeId: true);
    }

    private void ExecuteClientChange(string sql, string success, bool includeId = false)
    {
        try
        {
            using var connection = OpenConnection();
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.Parameters.AddWithValue("$name", _name.Text.Trim());
            command.Parameters.AddWithValue("$email", _email.Text.Trim());
            command.Parameters.AddWithValue("$phone", _phone.Text.Trim());
            if (includeId) command.Parameters.AddWithValue("$id", _selectedClientId!.Value);
            var changed = command.ExecuteNonQuery();
            _status.Text = changed == 1 ? success : "Запис не змінено: перевірте вибраний ID.";
            LoadClients();
        }
        catch (Exception ex)
        {
            _status.Text = "Операцію не виконано.";
            MessageBox.Show(this, ex.Message, "Помилка бази даних", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DeleteClient(object? sender, EventArgs e)
    {
        if (_selectedClientId is null) { _status.Text = "Виберіть клієнта у таблиці."; return; }
        if (MessageBox.Show(this, $"Видалити клієнта ID {_selectedClientId}?", "Підтвердження видалення", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        try
        {
            using var connection = OpenConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM clients WHERE client_id=$id;";
            command.Parameters.AddWithValue("$id", _selectedClientId.Value);
            var changed = command.ExecuteNonQuery();
            _status.Text = changed == 1 ? "Клієнта видалено." : "Запис не знайдено.";
            LoadClients();
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            _status.Text = "Видалення заборонене зовнішнім ключем.";
            MessageBox.Show(this, "Клієнта вже використано у бронюванні. Зовнішній ключ RESTRICT захистив пов’язані дані.", "Обмеження зв’язку", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            _status.Text = "Операцію не виконано.";
            MessageBox.Show(this, ex.Message, "Помилка бази даних", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ClearEditor()
    {
        if (_currentView != "clients") return;
        _selectedClientId = null;
        _name.Clear();
        _email.Clear();
        _phone.Clear();
    }
}


