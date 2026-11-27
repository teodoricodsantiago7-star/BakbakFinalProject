-- Run once in SSMS. Replaces the placeholder hashes in the seed data
-- with real PBKDF2 hashes that the BakbakUI login understands.
-- Dev passwords: admin01 / Admin@123   and   cashier01 / Cashier@123
-- Change them once Add User / Edit User exists.
USE BakBakDB;
GO

UPDATE Users SET PasswordHash = 'PBKDF2$100000$kMiyHlKBOJmoVeNNzkc06w==$WjqVp4xDOqmCIMAXRnmc4TtGecXfSh56TWDBp6MC+2Q=' WHERE Username = 'admin01';
UPDATE Users SET PasswordHash = 'PBKDF2$100000$DsreI0HCHRfi51y9U/rFmg==$CGKkZEKhusoCN/fJuLX3lmPT22vBPZ4pe4cjaNueMLc=' WHERE Username = 'cashier01';
GO

SELECT UserID, Username, Role, Status, LEFT(PasswordHash, 12) AS HashStart FROM Users;
GO
