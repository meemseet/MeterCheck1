-- MeterCheck: SQLite 3. Внешние ключи включаются приложением через PRAGMA foreign_keys=ON.
PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS Role(
 id_role INTEGER PRIMARY KEY AUTOINCREMENT,
 title TEXT NOT NULL UNIQUE
);
CREATE TABLE IF NOT EXISTS Employee(
 id_employee INTEGER PRIMARY KEY AUTOINCREMENT,
 full_name TEXT NOT NULL,
 login TEXT NOT NULL UNIQUE,
 password_hash TEXT NOT NULL,
 id_role INTEGER NOT NULL REFERENCES Role(id_role)
);
CREATE TABLE IF NOT EXISTS House(
 id_house INTEGER PRIMARY KEY AUTOINCREMENT,
 street TEXT NOT NULL,
 house_number TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS Apartment(
 id_apartment INTEGER PRIMARY KEY AUTOINCREMENT,
 id_house INTEGER NOT NULL REFERENCES House(id_house),
 number INTEGER NOT NULL CHECK(number > 0)
);
CREATE TABLE IF NOT EXISTS Resident(
 id_resident INTEGER PRIMARY KEY AUTOINCREMENT,
 full_name TEXT NOT NULL,
 phone TEXT,
 id_apartment INTEGER NOT NULL REFERENCES Apartment(id_apartment)
);
CREATE TABLE IF NOT EXISTS MeterType(
 id_type INTEGER PRIMARY KEY AUTOINCREMENT,
 name TEXT NOT NULL UNIQUE,
 resource TEXT NOT NULL,
 interval_years INTEGER NOT NULL CHECK(interval_years > 0)
);
CREATE TABLE IF NOT EXISTS Meter(
 id_meter INTEGER PRIMARY KEY AUTOINCREMENT,
 serial_number TEXT NOT NULL,
 install_date TEXT NOT NULL,
 is_active INTEGER NOT NULL DEFAULT 1 CHECK(is_active IN (0,1)),
 id_apartment INTEGER NOT NULL REFERENCES Apartment(id_apartment),
 id_type INTEGER NOT NULL REFERENCES MeterType(id_type)
);
CREATE TABLE IF NOT EXISTS Verification(
 id_verification INTEGER PRIMARY KEY AUTOINCREMENT,
 id_meter INTEGER NOT NULL REFERENCES Meter(id_meter),
 verified_on TEXT NOT NULL,
 valid_until TEXT NOT NULL,
 is_passed INTEGER NOT NULL CHECK(is_passed IN (0,1)),
 arshin_number TEXT,
 id_employee INTEGER NOT NULL REFERENCES Employee(id_employee),
 CHECK(valid_until > verified_on)
);
CREATE TABLE IF NOT EXISTS Notification(
 id_notification INTEGER PRIMARY KEY AUTOINCREMENT,
 id_meter INTEGER NOT NULL REFERENCES Meter(id_meter),
 id_employee INTEGER NOT NULL REFERENCES Employee(id_employee),
 sent_on TEXT NOT NULL,
 channel TEXT NOT NULL,
 note TEXT
);
CREATE TABLE IF NOT EXISTS Visit(
 id_visit INTEGER PRIMARY KEY AUTOINCREMENT,
 id_apartment INTEGER NOT NULL REFERENCES Apartment(id_apartment),
 planned_on TEXT NOT NULL,
 result TEXT,
 id_employee INTEGER NOT NULL REFERENCES Employee(id_employee)
);

-- Реестр происхождения данных: отделяет подтверждённые внешние сведения от учебных примеров.
CREATE TABLE IF NOT EXISTS DataProvenance(
 id_provenance INTEGER PRIMARY KEY AUTOINCREMENT,
 table_name TEXT NOT NULL,
 record_scope TEXT NOT NULL,
 origin_type TEXT NOT NULL CHECK(origin_type IN ('official_open_source','synthetic_demo','manual_project')),
 source_name TEXT NOT NULL,
 source_url TEXT,
 note TEXT NOT NULL,
 checked_on TEXT NOT NULL DEFAULT (date('now')),
 UNIQUE(table_name, record_scope, origin_type)
);

INSERT OR IGNORE INTO DataProvenance(table_name,record_scope,origin_type,source_name,source_url,note) VALUES
 ('House','все стартовые адреса из поставочного набора','synthetic_demo','Учебный набор MeterCheck',NULL,'Адреса ул. Ленина, ул. Мира и ул. Комсомольская в демонстрационном SQL не подтверждались по ГАР/ФИАС; считать примерами.'),
 ('Apartment','все стартовые квартиры','synthetic_demo','Учебный набор MeterCheck',NULL,'Номера квартир созданы для демонстрации связей с домами; не подтверждены как реальные объекты.'),
 ('Resident','все стартовые жители','synthetic_demo','Учебный набор MeterCheck',NULL,'ФИО и телефоны являются демонстрационными и не должны трактоваться как сведения о реальных людях.'),
 ('MeterType','категории типов приборов','manual_project','Модель предметной области MeterCheck',NULL,'Обобщённые категории воды, электричества и газа; это не выгрузка конкретных записей Госреестра утверждённых типов СИ.'),
 ('Meter','все стартовые серийные номера','synthetic_demo','Учебный набор MeterCheck',NULL,'Заводские номера ВОД-10001 и т.п. придуманы для демонстрации; совпадение с реальными приборами не проверялось.'),
 ('Verification','все стартовые результаты поверки','synthetic_demo','Учебный набор MeterCheck',NULL,'Даты, номера Аршин-EX и результаты заданы для демонстрации; не являются подтверждёнными записями ФГИС Аршин.'),
 ('Employee','все стартовые учётные записи','synthetic_demo','Учебный набор MeterCheck',NULL,'Имена/логины и хеши паролей предназначены только для локального демонстрационного входа.'),
 ('Notification','стартовое уведомление','synthetic_demo','Учебный набор MeterCheck',NULL,'Запись создана для проверки журнала уведомлений.'),
 ('Visit','стартовый визит','synthetic_demo','Учебный набор MeterCheck',NULL,'Запись создана для демонстрации планирования обходов.'),
 ('Role','справочник ролей','manual_project','Модель приложения MeterCheck',NULL,'Роли определены проектом и не импортированы из внешнего источника.');

INSERT OR IGNORE INTO Role(title) VALUES
 ('Инспектор'),('Мастер'),('Руководитель'),('Администратор');

INSERT OR IGNORE INTO Employee(full_name,login,password_hash,id_role) VALUES
 ('Администратор системы','admin','240BE518FABD2724DDB6F04EEB1DA5967448D7E831C08C8FA822809F74C720A9',(SELECT id_role FROM Role WHERE title='Администратор')),
 ('Иванов Сергей Петрович','inspector','D899F47283D49DCE931D95081A21C20051D0F70109FD9AE6D6774601274190DA',(SELECT id_role FROM Role WHERE title='Инспектор')),
 ('Петрова Анна Викторовна','master','E7BC2F973AFB8DFAF00FADFB19596741108BE08AB4A107C6A799C429B684C64A',(SELECT id_role FROM Role WHERE title='Мастер')),
 ('Сидоров Андрей Николаевич','manager','866485796CFA8D7C0CF7111640205B83076433547577511D81F8030AE99ECEA5',(SELECT id_role FROM Role WHERE title='Руководитель'));

INSERT INTO House(street,house_number)
SELECT 'ул. Ленина','12' WHERE NOT EXISTS(SELECT 1 FROM House WHERE street='ул. Ленина' AND house_number='12');
INSERT INTO House(street,house_number)
SELECT 'ул. Мира','7' WHERE NOT EXISTS(SELECT 1 FROM House WHERE street='ул. Мира' AND house_number='7');
INSERT INTO House(street,house_number)
SELECT 'ул. Комсомольская','25' WHERE NOT EXISTS(SELECT 1 FROM House WHERE street='ул. Комсомольская' AND house_number='25');

INSERT INTO Apartment(id_house,number)
SELECT h.id_house,v.number FROM (
 SELECT 'ул. Ленина' street,'12' house_number,1 number UNION ALL
 SELECT 'ул. Ленина','12',2 UNION ALL SELECT 'ул. Ленина','12',3 UNION ALL
 SELECT 'ул. Мира','7',1 UNION ALL SELECT 'ул. Мира','7',2 UNION ALL
 SELECT 'ул. Комсомольская','25',1
) v JOIN House h ON h.street=v.street AND h.house_number=v.house_number
WHERE NOT EXISTS(SELECT 1 FROM Apartment a WHERE a.id_house=h.id_house AND a.number=v.number);

INSERT INTO Resident(full_name,phone,id_apartment)
SELECT v.full_name,v.phone,a.id_apartment FROM (
 SELECT 'Кузнецова Мария Ивановна' full_name,'+7-900-000-00-01' phone,'ул. Ленина' street,'12' house_number,1 apt UNION ALL
 SELECT 'Смирнов Алексей Олегович','+7-900-000-00-02','ул. Ленина','12',2 UNION ALL
 SELECT 'Васильева Елена Сергеевна','+7-900-000-00-03','ул. Ленина','12',3 UNION ALL
 SELECT 'Морозов Дмитрий Павлович','+7-900-000-00-04','ул. Мира','7',1 UNION ALL
 SELECT 'Фёдорова Ольга Николаевна','+7-900-000-00-05','ул. Мира','7',2 UNION ALL
 SELECT 'Николаев Артём Игоревич','+7-900-000-00-06','ул. Комсомольская','25',1
) v JOIN House h ON h.street=v.street AND h.house_number=v.house_number
JOIN Apartment a ON a.id_house=h.id_house AND a.number=v.apt
WHERE NOT EXISTS(SELECT 1 FROM Resident r WHERE r.full_name=v.full_name AND r.id_apartment=a.id_apartment);

INSERT OR IGNORE INTO MeterType(name,resource,interval_years) VALUES
 ('Счётчик холодной воды','Холодная вода',6),
 ('Счётчик горячей воды','Горячая вода',6),
 ('Счётчик электроэнергии','Электроэнергия',16),
 ('Счётчик газа','Газ',10);

INSERT INTO Meter(serial_number,install_date,id_apartment,id_type)
SELECT v.serial,v.inst,a.id_apartment,t.id_type FROM (
 SELECT 'ВОД-10001' serial,'2021-02-10' inst,'ул. Ленина' street,'12' house_number,1 apt,'Счётчик холодной воды' meter_type UNION ALL
 SELECT 'ВОД-10002','2021-02-10','ул. Ленина','12',1,'Счётчик горячей воды' UNION ALL
 SELECT 'ЭЛ-20001','2020-05-15','ул. Ленина','12',2,'Счётчик электроэнергии' UNION ALL
 SELECT 'ВОД-10003','2022-08-01','ул. Ленина','12',3,'Счётчик холодной воды' UNION ALL
 SELECT 'ГАЗ-30001','2020-11-20','ул. Мира','7',1,'Счётчик газа' UNION ALL
 SELECT 'ВОД-10004','2021-06-05','ул. Мира','7',2,'Счётчик горячей воды' UNION ALL
 SELECT 'ЭЛ-20002','2019-03-12','ул. Комсомольская','25',1,'Счётчик электроэнергии'
) v JOIN House h ON h.street=v.street AND h.house_number=v.house_number
JOIN Apartment a ON a.id_house=h.id_house AND a.number=v.apt
JOIN MeterType t ON t.name=v.meter_type
WHERE NOT EXISTS(SELECT 1 FROM Meter m WHERE m.serial_number=v.serial);

INSERT INTO Verification(id_meter,verified_on,valid_until,is_passed,arshin_number,id_employee)
SELECT m.id_meter,v.verified,v.valid,v.passed,v.arshin,e.id_employee FROM (
 SELECT 'ВОД-10001' serial,'2025-02-10' verified,'2027-02-10' valid,1 passed,'АРШИН-EX-0001' arshin UNION ALL
 SELECT 'ВОД-10002','2021-01-15','2026-12-30',1,'АРШИН-EX-0002' UNION ALL
 SELECT 'ЭЛ-20001','2020-05-15','2036-05-15',1,'АРШИН-EX-0003' UNION ALL
 SELECT 'ВОД-10003','2020-08-01','2026-08-01',1,'АРШИН-EX-0004' UNION ALL
 SELECT 'ГАЗ-30001','2020-11-20','2030-11-20',1,'АРШИН-EX-0005' UNION ALL
 SELECT 'ВОД-10004','2025-06-05','2027-06-05',1,'АРШИН-EX-0006' UNION ALL
 SELECT 'ЭЛ-20002','2019-03-12','2027-03-12',1,'АРШИН-EX-0007'
) v JOIN Meter m ON m.serial_number=v.serial
JOIN Employee e ON e.login='inspector'
WHERE NOT EXISTS(SELECT 1 FROM Verification x WHERE x.id_meter=m.id_meter AND x.arshin_number=v.arshin);

INSERT INTO Notification(id_meter,id_employee,sent_on,channel,note)
SELECT m.id_meter,e.id_employee,'2026-12-20','Телефон','Демонстрационная запись о напоминании'
FROM Meter m CROSS JOIN Employee e
WHERE m.serial_number='ВОД-10002' AND e.login='inspector'
AND NOT EXISTS(SELECT 1 FROM Notification n WHERE n.id_meter=m.id_meter AND n.sent_on='2026-12-20' AND n.channel='Телефон');

INSERT INTO Visit(id_apartment,planned_on,result,id_employee)
SELECT a.id_apartment,'2026-12-28',NULL,e.id_employee
FROM Apartment a JOIN House h ON h.id_house=a.id_house
CROSS JOIN Employee e
WHERE h.street='ул. Ленина' AND h.house_number='12' AND a.number=2 AND e.login='master'
AND NOT EXISTS(SELECT 1 FROM Visit v WHERE v.id_apartment=a.id_apartment AND v.planned_on='2026-12-28' AND v.id_employee=e.id_employee);

DROP VIEW IF EXISTS vw_MeterStatus;
CREATE VIEW vw_MeterStatus AS
SELECT m.id_meter,m.serial_number,mt.name AS meter_type,mt.resource,
 h.street,h.house_number,a.number AS apartment_number,
 last_ok.verified_on,last_ok.valid_until,
 CASE WHEN m.is_active=0 THEN 'Не активен'
      WHEN last_any.is_passed=0 THEN 'Не годен'
      WHEN last_ok.valid_until IS NULL THEN 'Нет поверки'
      WHEN last_ok.valid_until<date('now') THEN 'Просрочен'
      WHEN last_ok.valid_until<=date('now','+60 days') THEN 'Истекает'
      ELSE 'Действует' END AS meter_status,
 CASE WHEN last_ok.valid_until IS NULL THEN NULL
      ELSE CAST(julianday(last_ok.valid_until)-julianday(date('now')) AS INTEGER) END AS days_left
FROM Meter m
JOIN MeterType mt ON mt.id_type=m.id_type
JOIN Apartment a ON a.id_apartment=m.id_apartment
JOIN House h ON h.id_house=a.id_house
LEFT JOIN Verification last_ok ON last_ok.id_verification=(
 SELECT v.id_verification FROM Verification v
 WHERE v.id_meter=m.id_meter AND v.is_passed=1
 ORDER BY v.verified_on DESC,v.id_verification DESC LIMIT 1)
LEFT JOIN Verification last_any ON last_any.id_verification=(
 SELECT v.id_verification FROM Verification v
 WHERE v.id_meter=m.id_meter
 ORDER BY v.verified_on DESC,v.id_verification DESC LIMIT 1);
