-- Вибірка клієнтів для CRUD-таблиці
SELECT client_id AS ID, full_name AS ПІБ, email AS Email, phone AS Телефон
FROM clients
ORDER BY client_id;

-- JOIN турів з готелями та країнами
SELECT t.tour_id, t.tour_name, c.country_name, h.city, h.hotel_name,
       t.start_date, t.price_per_person
FROM tours AS t
JOIN hotels AS h ON h.hotel_id = t.hotel_id
JOIN countries AS c ON c.country_id = h.country_id
ORDER BY t.start_date;

-- Фільтрація турів за параметром максимальної ціни
SELECT t.tour_id, t.tour_name, c.country_name, t.start_date, t.price_per_person
FROM tours AS t
JOIN hotels AS h ON h.hotel_id = t.hotel_id
JOIN countries AS c ON c.country_id = h.country_id
WHERE t.price_per_person <= $maxPrice
ORDER BY t.price_per_person, t.start_date;

-- Кількість бронювань і сума платежів для кожного туру
SELECT t.tour_name,
       COUNT(DISTINCT b.booking_id) AS bookings_count,
       COALESCE(SUM(p.amount), 0) AS paid_total
FROM tours AS t
LEFT JOIN bookings AS b ON b.tour_id = t.tour_id
LEFT JOIN payments AS p ON p.booking_id = b.booking_id
GROUP BY t.tour_id, t.tour_name
ORDER BY paid_total DESC, t.tour_name;

-- CRUD-команди; параметри задаються окремо через SqliteCommand.Parameters
INSERT INTO clients(full_name, email, phone) VALUES($name, $email, $phone);
UPDATE clients SET full_name=$name, email=$email, phone=$phone WHERE client_id=$id;
DELETE FROM clients WHERE client_id=$id;
