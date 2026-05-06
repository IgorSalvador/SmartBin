CREATE DATABASE IF NOT EXISTS smartbin
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

CREATE USER IF NOT EXISTS 'smartbin_app'@'localhost' IDENTIFIED BY 'CHANGE_ME';
GRANT ALL PRIVILEGES ON smartbin.* TO 'smartbin_app'@'localhost';
FLUSH PRIVILEGES;
