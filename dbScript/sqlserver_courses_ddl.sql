-- SQL Server Course Database Schema
-- Database: coursedb

-- Create course database for storing course information and query audit records
-- This database is used for OpenTelemetry distributed tracing demonstration, showcasing SQL Server database operations and stored procedure tracing

-- Create database (if not exists)
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'coursedb')
BEGIN
    CREATE DATABASE coursedb;
END
GO

USE coursedb;
GO

-- Drop existing objects (if exist)
IF OBJECT_ID('dbo.course_query_audit', 'U') IS NOT NULL
    DROP TABLE dbo.course_query_audit;
GO

IF OBJECT_ID('dbo.courses', 'U') IS NOT NULL
    DROP TABLE dbo.courses;
GO

IF TYPE_ID('CourseIdList') IS NOT NULL
    DROP TYPE CourseIdList;
GO

IF OBJECT_ID('GetCoursesByIds', 'P') IS NOT NULL
    DROP PROCEDURE GetCoursesByIds;
GO

-- Create course audit table
-- This table is used to track course query operations, showcasing OpenTelemetry's tracing capability for database audit operations
CREATE TABLE [dbo].[course_query_audit](
	[audit_id] [int] IDENTITY(1,1) NOT NULL,
	[course_id] [int] NULL,
	[query_time] [datetime2](3) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[audit_id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

ALTER TABLE [dbo].[course_query_audit] ADD  CONSTRAINT [DF_course_query_audit_query_time]  DEFAULT (sysutcdatetime()) FOR [query_time]
GO

-- Create courses table
-- This table stores detailed course information, used to demonstrate OpenTelemetry's tracing of complex table operations
CREATE TABLE [dbo].[courses](
	[id] [int] IDENTITY(1,1) NOT NULL,
	[code] [varchar](20) NOT NULL,
	[name] [varchar](100) NOT NULL,
	[description] [text] NULL,
	[credits] [int] NOT NULL,
	[instructor] [varchar](50) NOT NULL,
	[department] [varchar](50) NOT NULL,
	[start_date] [datetime] NOT NULL,
	[end_date] [datetime] NOT NULL,
	[max_students] [int] NOT NULL,
	[current_students] [int] NOT NULL,
	[is_active] [bit] NOT NULL,
	[price] [decimal](10, 2) NOT NULL,
	[created_at] [datetime] NOT NULL,
	[updated_at] [datetime] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

-- Add default constraints
ALTER TABLE [dbo].[courses] ADD  DEFAULT ((0)) FOR [current_students]
GO
ALTER TABLE [dbo].[courses] ADD  DEFAULT ((1)) FOR [is_active]
GO
ALTER TABLE [dbo].[courses] ADD  DEFAULT ((0.00)) FOR [price]
GO
ALTER TABLE [dbo].[courses] ADD  DEFAULT (getdate()) FOR [created_at]
GO
ALTER TABLE [dbo].[courses] ADD  DEFAULT (getdate()) FOR [updated_at]
GO

-- Add check constraints
ALTER TABLE [dbo].[courses]  WITH CHECK ADD  CONSTRAINT [chk_current_students_lte_max] CHECK  (([current_students]<=[max_students]))
GO
ALTER TABLE [dbo].[courses] CHECK CONSTRAINT [chk_current_students_lte_max]
GO
ALTER TABLE [dbo].[courses]  WITH CHECK ADD  CONSTRAINT [chk_end_date_after_start_date] CHECK  (([end_date]>[start_date]))
GO
ALTER TABLE [dbo].[courses] CHECK CONSTRAINT [chk_end_date_after_start_date]
GO
ALTER TABLE [dbo].[courses]  WITH CHECK ADD CHECK  (([credits]>=(1) AND [credits]<=(10)))
GO
ALTER TABLE [dbo].[courses]  WITH CHECK ADD CHECK  (([current_students]>=(0)))
GO
ALTER TABLE [dbo].[courses]  WITH CHECK ADD CHECK  (([max_students]>=(1) AND [max_students]<=(500)))
GO
ALTER TABLE [dbo].[courses]  WITH CHECK ADD CHECK  (([price]>=(0) AND [price]<=(100000)))
GO

-- Create table-valued parameter type for stored procedure parameter passing
-- This type is used to demonstrate OpenTelemetry's tracing of complex stored procedure parameters
CREATE TYPE CourseIdList AS TABLE
(
    CourseId INT NOT NULL
);
GO

-- Create stored procedure: GetCoursesByIds
-- This stored procedure is used for OpenTelemetry tracing demonstration, showcasing stored procedure call tracing capability
CREATE PROCEDURE [dbo].[GetCoursesByIds]
    @CourseIds CourseIdList READONLY
AS
BEGIN
    SET NOCOUNT ON;
    
    -- Retrieve course details (simplified for tracing demonstration)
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

-- Grant execution permissions
GRANT EXECUTE ON TYPE::CourseIdList TO PUBLIC;
GRANT EXECUTE ON GetCoursesByIds TO PUBLIC;
GO

-- Create performance indexes
CREATE INDEX idx_courses_code ON courses(code);
CREATE INDEX idx_courses_department ON courses(department);
CREATE INDEX idx_courses_instructor ON courses(instructor);
CREATE INDEX idx_courses_active ON courses(is_active) WHERE is_active = 1;
CREATE INDEX idx_courses_dates ON courses(start_date, end_date);
CREATE INDEX idx_course_query_audit_course_id ON course_query_audit(course_id);
CREATE INDEX idx_course_query_audit_query_time ON course_query_audit(query_time);
GO

-- Insert sample data for OpenTelemetry tracing demonstration
-- This data simulates real course records, used to demonstrate database operation tracing scenarios
INSERT INTO courses (
  code,
  name,
  description,
  credits,
  instructor,
  department,
  start_date,
  end_date,
  max_students,
  current_students,
  price,
  is_active
) VALUES
('CS101', 'Introduction to Programming', 'Learn basic programming concepts and C# language', 3, 'Prof. Wilson', 'Computer Science', '2024-11-01 09:00:00', '2025-03-01 18:00:00', 50, 45, 15000.00, 1),
('CS201', 'Data Structures and Algorithms', 'Study fundamental data structures and algorithm analysis', 4, 'Prof. Lee', 'Computer Science', '2024-12-01 10:00:00', '2025-05-01 18:00:00', 40, 38, 18000.00, 1),
('AI301', 'Machine Learning Fundamentals', 'Introduction to basic machine learning concepts and applications', 4, 'Prof. Zhang', 'Artificial Intelligence', '2025-01-01 09:00:00', '2025-06-01 18:00:00', 30, 25, 20000.00, 1),
('SE401', 'Software Engineering', 'Software development process and project management', 3, 'Prof. Chen', 'Software Engineering', '2025-02-01 09:00:00', '2025-07-01 18:00:00', 35, 20, 16000.00, 1),
('DB301', 'Database Systems', 'Learn relational database design and management', 3, 'Prof. Lin', 'Information Management', '2024-10-01 09:00:00', '2025-03-01 18:00:00', 45, 42, 14000.00, 0),
('CS301', 'Operating Systems', 'Operating system concepts and design study', 4, 'Prof. Johnson', 'Computer Science', '2025-01-15 09:00:00', '2025-06-15 18:00:00', 40, 35, 17000.00, 1),
('AI302', 'Deep Learning', 'Advanced deep learning architectures and applications', 4, 'Prof. Zhang', 'Artificial Intelligence', '2025-03-01 10:00:00', '2025-08-01 18:00:00', 30, 22, 22000.00, 1),
('SE402', 'Agile Development', 'Agile methodologies and practices in software development', 3, 'Prof. Chen', 'Software Engineering', '2025-04-01 09:00:00', '2025-09-01 18:00:00', 35, 18, 15500.00, 1),
('CS401', 'Computer Networks', 'Network protocols, architecture, and security', 3, 'Prof. Wilson', 'Computer Science', '2025-05-01 09:00:00', '2025-10-01 18:00:00', 45, 40, 16000.00, 1),
('DS401', 'Big Data Analytics', 'Processing and analysis of large datasets', 4, 'Prof. Sun', 'Data Science', '2025-02-15 09:00:00', '2025-07-15 18:00:00', 35, 30, 19000.00, 1),
('IT301', 'Cloud Computing', 'Cloud service models and deployment strategies', 3, 'Prof. Wu', 'Information Technology', '2025-03-15 10:00:00', '2025-08-15 18:00:00', 40, 32, 16500.00, 1),
('CS102', 'Object-Oriented Programming', 'Object-oriented programming principles and design patterns', 3, 'Prof. Lee', 'Computer Science', '2025-01-10 09:00:00', '2025-05-10 18:00:00', 50, 48, 14500.00, 1),
('AI303', 'Natural Language Processing', 'Human language processing and understanding', 4, 'Prof. Zhang', 'Artificial Intelligence', '2025-04-15 09:00:00', '2025-09-15 18:00:00', 30, 25, 21000.00, 1),
('SE403', 'Software Testing', 'Software testing techniques and quality assurance', 3, 'Prof. Chen', 'Software Engineering', '2025-05-15 09:00:00', '2025-10-15 18:00:00', 35, 28, 15000.00, 1),
('CS202', 'Algorithm Design', 'Advanced algorithm design and analysis techniques', 4, 'Prof. Lee', 'Computer Science', '2025-02-01 09:00:00', '2025-07-01 18:00:00', 40, 36, 17500.00, 1);
GO

-- Insert sample audit data
INSERT INTO course_query_audit (course_id) VALUES (1), (2), (3), (4), (5);
GO

-- View created data for verification
SELECT * FROM courses ORDER BY code;
SELECT * FROM course_query_audit ORDER BY query_time DESC;
GO

-- Test stored procedure to demonstrate OpenTelemetry tracing capability
PRINT 'Testing stored procedure GetCoursesByIds...';
GO

DECLARE @CourseIds AS CourseIdList;
INSERT INTO @CourseIds (CourseId) VALUES (1), (2), (3);

EXEC GetCoursesByIds @CourseIds = @CourseIds;
GO

PRINT 'SQL Server database schema created successfully!';
GO
