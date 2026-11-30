using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using StudentContingent.Domain.Model;

Console.OutputEncoding = Encoding.UTF8;
try { Run(args); }
catch (Exception ex) { Console.Error.WriteLine("Ошибка: " + ex.Message); Environment.ExitCode = 1; }

static void Run(string[] args)
{
    if (args.Length != 1 || !File.Exists(args[0]))
        throw new InvalidOperationException("Укажите существующий файл учебной SQLite-базы. Новая база не создаётся.");
    if (Process.GetProcessesByName("StudentContingent.API").Length != 0)
        throw new InvalidOperationException("Сначала закройте окно сервера и остановите отладку API.");
    var file = Path.GetFullPath(args[0]);
    using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file, Mode = SqliteOpenMode.ReadWrite, ForeignKeys = true }.ToString());
    db.Open();
    var movements = ReadMovements(db).Where(m => !OrderRules.CanApply(m.OrderType,m.EventType)).ToList();
    if (movements.Count == 0) { Console.WriteLine("Несовместимых или неопределённых оснований не найдено. База не изменена."); return; }
    Console.WriteLine("Разовое исправление основания в УЧЕБНОЙ базе. Закройте сервер и интерфейс.");
    Console.WriteLine("Статусы, даты, группы и события не удаляются. Меняется только ссылка на приказ.");
    for (var i=0;i<movements.Count;i++)
    {
        var m=movements[i];
        Console.WriteLine($"{i+1}. {m.Name}, зачётка {m.Book}: {OrderRules.TypeFor(m.EventType)}, событие {m.Date:dd.MM.yyyy}; основание № {m.OrderNumber} — {m.OrderType}");
    }
    Console.WriteLine("Номер строки для исправления (Enter — выход без изменений):");
    var index=Choose(movements.Count);if(index<0)return;
    var movement=movements[index];
    var orders=ReadOrders(db).Where(o=>o.Id!=movement.OrderId && o.Date.Date<=movement.Date.Date && OrderRules.CanApply(o.Type,movement.EventType)).ToList();
    if(orders.Count==0) throw new InvalidOperationException("Подходящих приказов нет. Сначала зарегистрируйте в программе приказ «"+OrderRules.TypeFor(movement.EventType)+"» с датой не позже события. Затем закройте программу и повторите запуск.");
    for(var i=0;i<orders.Count;i++)Console.WriteLine($"{i+1}. № {orders[i].Number} от {orders[i].Date:dd.MM.yyyy} — {orders[i].Type}");
    Console.WriteLine("Номер правильного приказа (Enter — выход без изменений):");
    index=Choose(orders.Count);if(index<0)return;
    var order=orders[index];
    Console.WriteLine($"Будет исправлено только основание события студента {movement.Name}: № {movement.OrderNumber} → № {order.Number}.");
    Console.WriteLine("Для подтверждения введите ИСПРАВИТЬ (любая другая строка — выход):");
    if(Console.ReadLine()?.Trim()!="ИСПРАВИТЬ"){Console.WriteLine("Отменено. База не изменена.");return;}

    //резервная копия базы
    var folder=Path.Combine(Path.GetDirectoryName(file)!,".order-repair-backups");Directory.CreateDirectory(folder);
    var stamp=DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+"_"+Guid.NewGuid().ToString("N")[..6];
    var backup=Path.Combine(folder,$"before-basis-fix-{stamp}.db");
    using(var target=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=backup,Mode=SqliteOpenMode.ReadWriteCreate}.ToString()))
    {target.Open();db.BackupDatabase(target);}
    var audit=Path.Combine(folder,$"basis-fix-{stamp}.json");
    var info=new { Operation="RepairIncorrectTestOrderBasis", PreparedAt=DateTimeOffset.Now,
        MovementId=movement.Id,StudentId=movement.StudentId,OldOrderId=movement.OrderId,NewOrderId=order.Id,
        EventType=movement.EventType.ToString(),movement.Date,Backup=Path.GetFileName(backup) };
    File.WriteAllText(audit,JsonSerializer.Serialize(info,new JsonSerializerOptions{WriteIndented=true}));

    using(var transaction=db.BeginTransaction(deferred:false))
    {
        var current=ReadMovements(db,transaction).SingleOrDefault(m=>m.Id==movement.Id);
        var replacement=ReadOrders(db,transaction).SingleOrDefault(o=>o.Id==order.Id);
        if(current is null || replacement is null || current!=movement || replacement!=order || OrderRules.CanApply(current.OrderType,current.EventType)
            || !OrderRules.CanApply(replacement.Type,current.EventType) || replacement.Date.Date>current.Date.Date)
            throw new InvalidOperationException("Данные изменились. Исправление не выполнено; обновите список и повторите.");
        using var cmd=db.CreateCommand();cmd.Transaction=transaction;
        cmd.CommandText="UPDATE MovementEvents SET OrderId=@new WHERE Id=@id AND OrderId=@old AND StudentId=@student";
        cmd.Parameters.AddWithValue("@new",order.Id);cmd.Parameters.AddWithValue("@id",movement.Id);
        cmd.Parameters.AddWithValue("@old",movement.OrderId);cmd.Parameters.AddWithValue("@student",movement.StudentId);
        if(cmd.ExecuteNonQuery()!=1)throw new InvalidOperationException("Событие изменилось. Исправление отменено.");
        transaction.Commit();
    }
    Console.WriteLine("Основание исправлено. Статус, группа, дата и число событий сохранены.");
    try { File.WriteAllText(audit,JsonSerializer.Serialize(new { CompletedAt=DateTimeOffset.Now,Repair=info },new JsonSerializerOptions{WriteIndented=true})); }
    catch (IOException) { Console.WriteLine("В базе исправление выполнено; файл журнала содержит первоначальные сведения о замене."); }
    Console.WriteLine("Резервная копия: "+backup);Console.WriteLine("Запись старого и нового основания: "+audit);
    Console.WriteLine("Если нужно исправить другую строку, запустите утилиту повторно.");
}

static int Choose(int count)
{
    var text=Console.ReadLine();if(string.IsNullOrWhiteSpace(text)){Console.WriteLine("Отменено. База не изменена.");return -1;}
    if(!int.TryParse(text,out var number)||number<1||number>count)throw new InvalidOperationException("Номер строки вне списка. База не изменена.");
    return number-1;
}
static List<MovementRow> ReadMovements(SqliteConnection db,SqliteTransaction? transaction=null)
{
    using var cmd=db.CreateCommand();cmd.Transaction=transaction;
    cmd.CommandText="SELECT m.Id,m.StudentId,m.EventType,m.EffectiveDate,m.OrderId,o.Number,o.OrderType,s.LastName || ' ' || s.FirstName || ' ' || s.MiddleName,s.RecordBookNumber FROM MovementEvents m JOIN Orders o ON o.Id=m.OrderId JOIN Students s ON s.Id=m.StudentId ORDER BY m.EffectiveDate,m.SequenceNumber,m.Id";
    using var reader=cmd.ExecuteReader();var rows=new List<MovementRow>();
    while(reader.Read())
    {
        if(!Enum.TryParse<MovementType>(reader.GetString(2),out var type)||!Enum.IsDefined(type))
            throw new InvalidOperationException("В базе неизвестный вид события. Автоматическое исправление остановлено.");
        rows.Add(new(reader.GetString(0),reader.GetString(1),type,reader.GetDateTime(3),reader.GetString(4),reader.GetString(5),reader.GetString(6),reader.GetString(7).Trim(),reader.GetString(8)));
    }
    return rows;
}
static List<OrderRow> ReadOrders(SqliteConnection db,SqliteTransaction? transaction=null)
{
    using var cmd=db.CreateCommand();cmd.Transaction=transaction;cmd.CommandText="SELECT Id,Number,Date,OrderType FROM Orders ORDER BY Date,Number";
    using var reader=cmd.ExecuteReader();var rows=new List<OrderRow>();
    while(reader.Read())rows.Add(new(reader.GetString(0),reader.GetString(1),reader.GetDateTime(2),reader.GetString(3)));
    return rows;
}
record MovementRow(string Id,string StudentId,MovementType EventType,DateTime Date,string OrderId,string OrderNumber,string OrderType,string Name,string Book);
record OrderRow(string Id,string Number,DateTime Date,string Type);
