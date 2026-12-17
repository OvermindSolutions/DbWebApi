-- Objects used by the integration tests. Each batch is separated by a line containing only GO.
IF DB_ID('DbWebApiTest') IS NULL CREATE DATABASE DbWebApiTest;
GO
USE DbWebApiTest;
GO
IF OBJECT_ID('dbo.people') IS NOT NULL DROP TABLE dbo.people;
IF OBJECT_ID('dbo.get_people') IS NOT NULL DROP PROCEDURE dbo.get_people;
IF OBJECT_ID('dbo.two_sets') IS NOT NULL DROP PROCEDURE dbo.two_sets;
IF OBJECT_ID('dbo.add_numbers') IS NOT NULL DROP PROCEDURE dbo.add_numbers;
IF OBJECT_ID('dbo.echo_bytes') IS NOT NULL DROP PROCEDURE dbo.echo_bytes;
IF OBJECT_ID('dbo.sum_tvp') IS NOT NULL DROP PROCEDURE dbo.sum_tvp;
IF TYPE_ID('dbo.int_list') IS NOT NULL DROP TYPE dbo.int_list;
GO
CREATE TABLE dbo.people (person_id INT PRIMARY KEY, full_name NVARCHAR(100) NOT NULL, birth_date DATETIME NULL, salary DECIMAL(10,2) NULL);
INSERT dbo.people VALUES (1, N'Ada Lovelace', '1815-12-10', 1000.50), (2, N'Alan Turing', '1912-06-23', 2000.25), (3, N'Grace "Amazing" Hopper', '1906-12-09', NULL);
GO
CREATE PROCEDURE dbo.get_people @min_id INT = 0, @out_count INT OUTPUT
AS
BEGIN
	SET NOCOUNT ON;
	SELECT person_id, full_name, birth_date, salary FROM dbo.people WHERE person_id >= @min_id ORDER BY person_id;
	SELECT @out_count = COUNT(*) FROM dbo.people WHERE person_id >= @min_id;
	RETURN 7;
END
GO
CREATE PROCEDURE dbo.two_sets
AS
BEGIN
	SET NOCOUNT ON;
	SELECT 1 AS a, N'x' AS b;
	SELECT 2 AS c;
END
GO
CREATE PROCEDURE dbo.add_numbers @a INT, @b INT, @sum INT OUTPUT
AS
BEGIN
	SET @sum = @a + @b;
END
GO
CREATE PROCEDURE dbo.echo_bytes @data VARBINARY(MAX), @label NVARCHAR(50) = NULL
AS
BEGIN
	SET NOCOUNT ON;
	SELECT DATALENGTH(@data) AS byte_count, @label AS label;
END
GO
CREATE TYPE dbo.int_list AS TABLE (n INT NOT NULL);
GO
CREATE PROCEDURE dbo.sum_tvp @items dbo.int_list READONLY
AS
BEGIN
	SET NOCOUNT ON;
	SELECT SUM(n) AS total, COUNT(*) AS item_count FROM @items;
END
GO
