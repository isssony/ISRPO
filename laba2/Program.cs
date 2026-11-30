using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Hotel
{
    class Room
    {
        public int Number, Capacity;
        public string Comfort;
        public decimal Price;
    }

    class Booking
    {
        public int Id, Bed;
        public Room Room;
        public string Guest, Contact;
        public DateTime Start, End;
        public DateTime? Arrival, Departure;
        public decimal Paid;
    }

    class Employee
    {
        public string Name, Position;
    }

    class Shift
    {
        public DateTime Date;
        public Employee Employee;
    }

    // Общая область данных гостиницы
    class HotelData
    {
        public List<Room> Rooms = new List<Room>
        {
            new Room { Number = 101, Capacity = 2, Comfort = "Стандарт", Price = 1500 },
            new Room { Number = 102, Capacity = 3, Comfort = "Стандарт", Price = 1200 },
            new Room { Number = 201, Capacity = 2, Comfort = "Комфорт", Price = 2500 }
        };
        public List<Booking> Bookings = new List<Booking>();
        public List<Employee> Employees = new List<Employee>();
        public List<Shift> Shifts = new List<Shift>();
    }

    class Program
    {
        // Головной управляющий модуль
        static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            HotelData data = new HotelData();
            AddEmployees(data, "Горничная", 15);
            AddEmployees(data, "Ресепшионист", 8);
            AddEmployees(data, "Директор", 2);

            while (true)
            {
                Console.WriteLine("\n ИНФОРМАЦИОННАЯ СИСТЕМА ГОСТИНИЦЫ");
                Console.WriteLine("1. Бронирование и проживание");
                Console.WriteLine("2. Финансовый отчёт");
                Console.WriteLine("3. График сотрудников");
                Console.WriteLine("0. Выход");
                Console.Write("Выберите раздел: ");
                string choice = Console.ReadLine();
                if (choice == null || choice == "0") return;
                switch (choice)
                {
                    case "1":
                        Console.WriteLine(ManageAccommodation(data)
                            ? "Операция выполнена." : "Операция не выполнена.");
                        break;
                    case "2": ManageFinance(data); break;
                    case "3":
                        Console.WriteLine(ManageSchedule(data)
                            ? "График сохранён." : "График не создан.");
                        break;
                    default: Console.WriteLine("Неизвестный раздел."); break;
                }
            }
        }

        // Модуль бронирования и проживания
        static bool ManageAccommodation(HotelData data)
        {
            Console.WriteLine("1. Забронировать место\n2. Заселить клиента\n3. Выселить клиента\n4. Список бронирований");
            Console.WriteLine($"Всего бронирований: {data.Bookings.Count}");
            Console.Write("Выберите операцию: ");
            switch (Console.ReadLine())
            {
                case "1":
                    Console.Write("ФИО клиента: ");
                    string guest = Console.ReadLine() ?? "";
                    Console.Write("Контакт клиента: ");
                    string contact = Console.ReadLine() ?? "";
                    if (string.IsNullOrWhiteSpace(guest) || string.IsNullOrWhiteSpace(contact)) return false;
                    DateTime start, end;
                    if (!ReadDate("Дата заезда", out start) || !ReadDate("Дата выезда", out end) || end <= start)
                    {
                        Console.WriteLine("Некорректный период."); return false;
                    }
                    Console.Write("Минимальная вместимость номера: ");
                    int capacity;
                    if (!int.TryParse(Console.ReadLine(), out capacity) || capacity < 1) return false;
                    Console.Write("Комфортность (Стандарт/Комфорт): ");
                    string comfort = Console.ReadLine() ?? "";
                    Console.Write("Максимальная цена места за сутки: ");
                    decimal price;
                    if (!decimal.TryParse(Console.ReadLine(), out price) || price <= 0) return false;
                    foreach (Room room in data.Rooms)
                    {
                        if (room.Capacity < capacity || room.Price > price ||
                            !room.Comfort.Equals(comfort.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
                        for (int bed = 1; bed <= room.Capacity; bed++)
                        {
                            bool occupied = data.Bookings.Any(b => b.Room.Number == room.Number && b.Bed == bed
                                && start < (b.Departure ?? b.End) && end > b.Start);
                            if (occupied) continue;
                            Booking booking = new Booking
                            {
                                Id = data.Bookings.Count + 1,
                                Room = room,
                                Bed = bed,
                                Guest = guest,
                                Contact = contact,
                                Start = start,
                                End = end
                            };
                            data.Bookings.Add(booking);
                            Console.WriteLine($"Бронь №{booking.Id}: номер {room.Number}, место {bed}.");
                            Console.WriteLine($"Стоимость по плану: {(end - start).Days * room.Price} руб.");
                            return true;
                        }
                    }
                    Console.WriteLine("Подходящих свободных мест нет."); return false;
                case "2":
                    Booking arriving = FindBooking(data);
                    DateTime arrival;
                    if (arriving == null || arriving.Arrival.HasValue || !ReadDate("Фактическая дата заезда", out arrival)
                        || arrival < arriving.Start || arrival >= arriving.End) return false;
                    if (data.Bookings.Any(b => b != arriving && b.Room.Number == arriving.Room.Number && b.Bed == arriving.Bed
                        && b.Arrival.HasValue && !b.Departure.HasValue))
                    { Console.WriteLine("Место ещё не освобождено."); return false; }
                    arriving.Arrival = arrival;
                    Console.WriteLine($"Клиент {arriving.Guest} заселён."); return true;
                case "3":
                    Booking leaving = FindBooking(data);
                    DateTime departure;
                    if (leaving == null || !leaving.Arrival.HasValue || leaving.Departure.HasValue
                        || !ReadDate("Фактическая дата выезда", out departure)
                        || departure < leaving.Arrival.Value || departure > leaving.End) return false;
                    int nights = Math.Max(1, (departure - leaving.Arrival.Value).Days);
                    leaving.Paid = nights * leaving.Room.Price;
                    leaving.Departure = departure;
                    Console.WriteLine($"Клиент выселен. Оплачено: {leaving.Paid} руб."); return true;
                case "4":
                    if (data.Bookings.Count == 0) Console.WriteLine("Бронирований нет.");
                    foreach (Booking b in data.Bookings)
                    {
                        string status = b.Departure.HasValue ? "Выселен" : b.Arrival.HasValue ? "Заселён" : "Забронировано";
                        Console.WriteLine($"№{b.Id}: {b.Guest}, номер {b.Room.Number}, место {b.Bed}, " +
                            $"{b.Start:dd.MM.yyyy} — {b.End:dd.MM.yyyy}, {status}");
                    }
                    return true;
                default: return false;
            }
        }

        // Модуль финансового учёта
        static void ManageFinance(HotelData data)
        {
            Console.WriteLine("\n ФИНАНСОВЫЙ ОТЧЁТ");
            foreach (Booking b in data.Bookings.Where(b => b.Departure.HasValue))
                Console.WriteLine($"Бронь №{b.Id}: {b.Guest}, оплата {b.Paid} руб.");
            Console.WriteLine($"Полученный доход: {data.Bookings.Sum(b => b.Paid)} руб.");
            Console.WriteLine($"Плановая стоимость незавершённых броней: " +
                $"{data.Bookings.Where(b => !b.Departure.HasValue).Sum(b => (b.End - b.Start).Days * b.Room.Price)} руб.");
            Console.WriteLine($"Всего бронирований: {data.Bookings.Count}");
            Console.WriteLine($"Дата отчёта: {DateTime.Now:dd.MM.yyyy HH:mm}");
        }

        // Модуль составления графика сотрудников
        static bool ManageSchedule(HotelData data)
        {
            Console.Write("Год: ");
            int year, month;
            if (!int.TryParse(Console.ReadLine(), out year) || year < 1 || year > 9999) return false;
            Console.Write("Месяц (1–12): ");
            if (!int.TryParse(Console.ReadLine(), out month) || month < 1 || month > 12) return false;
            int days = DateTime.DaysInMonth(year, month);
            var required = new Dictionary<string, int> { { "Горничная", 10 }, { "Ресепшионист", 5 }, { "Директор", 1 } };
            var plan = new List<Shift>();
            foreach (var role in required)
            {
                var staff = data.Employees.Where(e => e.Position == role.Key).ToList();
                if (staff.Count < role.Value) return false;
                for (int day = 1; day <= days; day++)
                    for (int i = 0; i < role.Value; i++)
                        plan.Add(new Shift
                        {
                            Date = new DateTime(year, month, day),
                            Employee = staff[((day - 1) * role.Value + i) % staff.Count]
                        });
            }
            // Проверка ежедневной численности и не менее 8 выходных
            bool coverage = Enumerable.Range(1, days).All(day => required.All(role =>
                plan.Count(s => s.Date.Day == day && s.Employee.Position == role.Key) == role.Value));
            bool rest = data.Employees.All(e => days - plan.Count(s => s.Employee == e) >= 8);
            if (!coverage || !rest)
            { Console.WriteLine("Невозможно соблюсти требования графика."); return false; }
            data.Shifts.RemoveAll(s => s.Date.Year == year && s.Date.Month == month);
            data.Shifts.AddRange(plan);
            Console.WriteLine("\nДата | Горничные | Ресепшионисты | Директора");
            foreach (var day in plan.GroupBy(s => s.Date).OrderBy(g => g.Key))
            {
                Console.WriteLine($"{day.Key:dd.MM.yyyy} | {day.Count(s => s.Employee.Position == "Горничная")} | " +
                    $"{day.Count(s => s.Employee.Position == "Ресепшионист")} | {day.Count(s => s.Employee.Position == "Директор")}");
                foreach (var role in required)
                    Console.WriteLine("  " + role.Key + ": " + string.Join(", ", day.Where(s => s.Employee.Position == role.Key)
                        .Select(s => s.Employee.Name.Substring(role.Key.Length + 1))));
            }
            Console.WriteLine("\nСотрудник | Рабочие дни | Выходные");
            foreach (Employee e in data.Employees)
            {
                int work = plan.Count(s => s.Employee == e);
                Console.WriteLine($"{e.Name} | {work} | {days - work}");
            }
            Console.WriteLine("Ежедневная численность соблюдена. У всех не менее 8 выходных.");
            return true;
        }

        // Вспомогательные функции ввода и начального заполнения
        static bool ReadDate(string title, out DateTime date)
        {
            Console.Write(title + " (дд.мм.гггг): ");
            return DateTime.TryParseExact(Console.ReadLine(), "dd.MM.yyyy", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out date);
        }
        static Booking FindBooking(HotelData data)
        {
            Console.Write("Номер бронирования: ");
            int id;
            return int.TryParse(Console.ReadLine(), out id) ? data.Bookings.Find(b => b.Id == id) : null;
        }
        static void AddEmployees(HotelData data, string position, int count)
        {
            for (int i = 1; i <= count; i++)
                data.Employees.Add(new Employee { Name = position + " " + i, Position = position });
        }
    }
}
