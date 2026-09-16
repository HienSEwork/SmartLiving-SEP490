INSERT INTO users (id, email, password_hash, display_name, role)
VALUES ('usr_demo_001', 'demo@smartliving.local', 'DEMO_ONLY_NOT_A_REAL_HASH', 'Demo Owner', 'OWNER');

INSERT INTO minihouses (id, name, address, created_by)
VALUES
    ('house_001', 'SmartLiving Riverside', 'Ninh Kieu, Can Tho', 'usr_demo_001'),
    ('house_002', 'SmartLiving Garden', 'Cai Rang, Can Tho', 'usr_demo_001');

INSERT INTO rooms (id, minihouse_id, room_code, monthly_price, status)
VALUES
    ('room_001', 'house_001', 'A-203', 3200000, 'OCCUPIED'),
    ('room_002', 'house_001', 'A-204', 3200000, 'AVAILABLE'),
    ('room_003', 'house_002', 'B-101', 2800000, 'OCCUPIED');
