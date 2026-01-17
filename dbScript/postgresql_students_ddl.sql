-- PostgreSQL Student Database Schema
-- Database: postgres

-- Create students table for storing basic student information
-- This table is used for OpenTelemetry distributed tracing demonstration, showcasing PostgreSQL database operation tracing

-- Drop existing table (if exists)
DROP TABLE IF EXISTS public.students CASCADE;

-- Create students table
-- This table stores basic student information, including personal and academic data
CREATE TABLE public.students (
	id serial4 NOT NULL,
	"name" varchar(50) NOT NULL,
	age int4 NOT NULL,
	email varchar(100) NOT NULL,
	major varchar(50) NOT NULL,
	enrollment_date timestamp NOT NULL DEFAULT CURRENT_TIMESTAMP,
	gpa numeric(3, 2) NOT NULL DEFAULT 0.00,
	created_at timestamp NOT NULL DEFAULT CURRENT_TIMESTAMP,
	updated_at timestamp NOT NULL DEFAULT CURRENT_TIMESTAMP,
	CONSTRAINT students_age_check CHECK (((age >= 16) AND (age <= 100))),
	CONSTRAINT students_email_key UNIQUE (email),
	CONSTRAINT students_gpa_check CHECK (((gpa >= 0.00) AND (gpa <= 4.00))),
	CONSTRAINT students_pkey PRIMARY KEY (id)
);

-- Create performance indexes
CREATE INDEX idx_students_email ON public.students USING btree (email);
CREATE INDEX idx_students_major ON public.students USING btree (major);

-- Insert sample data for OpenTelemetry tracing demonstration
-- This data simulates real student records, used to demonstrate database operation tracing scenarios
INSERT INTO students (name, age, email, major, enrollment_date, gpa) VALUES
('John Smith', 20, 'john.smith@example.com', 'Computer Science', '2023-09-01 10:00:00', 3.75),
('Jane Doe', 21, 'jane.doe@example.com', 'Software Engineering', '2023-09-01 11:00:00', 3.50),
('Michael Johnson', 22, 'michael.johnson@example.com', 'Artificial Intelligence', '2023-09-01 12:00:00', 3.90),
('Emily Davis', 19, 'emily.davis@example.com', 'Data Science', '2023-09-01 13:00:00', 3.20),
('Robert Brown', 20, 'robert.brown@example.com', 'Information Technology', '2023-09-01 14:00:00', 3.60),
('Sarah Wilson', 21, 'sarah.wilson@example.com', 'Computer Science', '2023-09-02 09:00:00', 3.45),
('David Miller', 22, 'david.miller@example.com', 'Software Engineering', '2023-09-02 10:00:00', 3.80),
('Lisa Taylor', 19, 'lisa.taylor@example.com', 'Artificial Intelligence', '2023-09-02 11:00:00', 3.30),
('James Anderson', 20, 'james.anderson@example.com', 'Data Science', '2023-09-02 12:00:00', 3.95),
('Mary Thomas', 21, 'mary.thomas@example.com', 'Information Technology', '2023-09-02 13:00:00', 3.25),
('Daniel Martinez', 22, 'daniel.martinez@example.com', 'Computer Science', '2023-09-03 09:00:00', 3.70),
('Jennifer Garcia', 19, 'jennifer.garcia@example.com', 'Software Engineering', '2023-09-03 10:00:00', 3.40),
('William Rodriguez', 20, 'william.rodriguez@example.com', 'Artificial Intelligence', '2023-09-03 11:00:00', 3.85),
('Patricia Lewis', 21, 'patricia.lewis@example.com', 'Data Science', '2023-09-03 12:00:00', 3.15),
('Charles Lee', 22, 'charles.lee@example.com', 'Information Technology', '2023-09-03 13:00:00', 3.65);

-- View created data for verification
SELECT * FROM students ORDER BY id;
