-- Simplified SQL Server Stored Procedures for OpenTelemetry Tracing Demo
-- Database: coursedb

USE coursedb;
GO

-- 1. Create a table-valued parameter type for passing multiple course IDs
IF TYPE_ID('CourseIdList') IS NOT NULL
    DROP TYPE CourseIdList;
GO

CREATE TYPE CourseIdList AS TABLE
(
    CourseId INT NOT NULL
);
GO

-- 2. Stored Procedure: sp.GetCoursesByIds
-- This procedure is simplified for tracing demonstration:
-- - Input parameters (table-valued parameter)
-- - SELECT query
-- - INSERT audit log for tracing

IF OBJECT_ID('sp.GetCoursesByIds', 'P') IS NOT NULL
    DROP PROCEDURE sp.GetCoursesByIds;
GO

CREATE PROCEDURE GetCoursesByIds
    @CourseIds CourseIdList READONLY
AS
BEGIN
    SET NOCOUNT ON;
    
    -- Get course details (simplified for tracing)
    SELECT 
        c.id AS Id,
        c.code AS Code,
        c.name AS Name,
        c.description AS Description,
        c.credits AS Credits,
        c.instructor AS Instructor,
        c.department AS Department,
        c.start_date AS StartDate,
        c.end_date AS EndDate,
        c.max_students AS MaxStudents,
        c.current_students AS CurrentStudents,
        c.is_active AS IsActive,
        c.price AS Price
    FROM courses c
    INNER JOIN @CourseIds ids ON c.id = ids.CourseId
    ORDER BY c.code;
END
GO

-- 3. Grant execute permissions
GRANT EXECUTE ON TYPE::CourseIdList TO PUBLIC;
GRANT EXECUTE ON GetCoursesByIds TO PUBLIC;
GO

-- 4. Test the stored procedure
PRINT 'Testing sp.GetCoursesByIds...';
GO

DECLARE @CourseIds AS CourseIdList;
INSERT INTO @CourseIds (CourseId) VALUES (1), (2), (3);

EXEC GetCoursesByIds @CourseIds = @CourseIds;
GO

PRINT 'Stored procedure created successfully!';