-- MySQL Course Mapping Database Schema
-- Database: example_db

-- Create student course mapping table for storing student-course relationships
-- This table is used for OpenTelemetry distributed tracing demonstration, showcasing cross-database operation tracing

-- Create database (if not exists)
CREATE DATABASE IF NOT EXISTS example_db;
USE example_db;

-- Drop existing table (if exists)
DROP TABLE IF EXISTS student_course_mappings;

-- Create student course mapping table
-- This table stores associations between students and courses, including grades and status
CREATE TABLE `student_course_mappings` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `student_id` int(11) NOT NULL,
  `course_id` int(11) NOT NULL,
  `enrollment_date` timestamp NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `grade` decimal(5,2) DEFAULT NULL,
  `status` enum('ENROLLED','COMPLETED','DROPPED') DEFAULT 'ENROLLED',
  `created_at` timestamp NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` timestamp NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  UNIQUE KEY `unique_student_course` (`student_id`,`course_id`),
  KEY `idx_student_id` (`student_id`),
  KEY `idx_course_id` (`course_id`),
  KEY `idx_status` (`status`)
) ENGINE=InnoDB AUTO_INCREMENT=1 DEFAULT CHARSET=utf8mb4;

-- Insert sample data for OpenTelemetry tracing demonstration
-- This data simulates real student course enrollment records, used to demonstrate cross-database tracing scenarios
INSERT INTO student_course_mappings (student_id, course_id, enrollment_date, grade, status) VALUES
-- Student 1 enrolls in courses 1, 2, 3
(1, 1, '2023-09-01 10:00:00', 85.5, 'COMPLETED'),
(1, 2, '2023-09-01 10:00:00', 92.0, 'COMPLETED'),
(1, 3, '2023-09-01 10:00:00', 88.5, 'COMPLETED'),

-- Student 2 enrolls in courses 4, 5, 6
(2, 4, '2023-09-01 11:00:00', 79.0, 'COMPLETED'),
(2, 5, '2023-09-01 11:00:00', 81.5, 'COMPLETED'),
(2, 6, '2023-09-01 11:00:00', 86.0, 'COMPLETED'),

-- Student 3 enrolls in courses 7, 8, 9
(3, 7, '2023-09-01 12:00:00', 94.5, 'COMPLETED'),
(3, 8, '2023-09-01 12:00:00', 89.0, 'COMPLETED'),
(3, 9, '2023-09-01 12:00:00', 91.5, 'COMPLETED'),

-- Student 4 enrolls in courses 10, 11, 12
(4, 10, '2023-09-01 13:00:00', 76.5, 'COMPLETED'),
(4, 11, '2023-09-01 13:00:00', 82.0, 'COMPLETED'),
(4, 12, '2023-09-01 13:00:00', 87.5, 'COMPLETED'),

-- Student 5 enrolls in courses 13, 14, 15
(5, 13, '2023-09-01 14:00:00', 90.0, 'COMPLETED'),
(5, 14, '2023-09-01 14:00:00', 84.5, 'COMPLETED'),
(5, 15, '2023-09-01 14:00:00', 88.0, 'COMPLETED'),

-- Additional enrollment records to demonstrate diverse tracing scenarios
(6, 1, '2023-09-02 09:00:00', NULL, 'ENROLLED'),
(6, 3, '2023-09-02 09:00:00', NULL, 'ENROLLED'),
(7, 2, '2023-09-02 10:00:00', 78.5, 'COMPLETED'),
(7, 5, '2023-09-02 10:00:00', 85.0, 'COMPLETED'),
(8, 7, '2023-09-02 11:00:00', 92.5, 'COMPLETED'),
(8, 9, '2023-09-02 11:00:00', NULL, 'ENROLLED'),
(9, 11, '2023-09-02 12:00:00', 80.0, 'COMPLETED'),
(9, 13, '2023-09-02 12:00:00', 86.5, 'COMPLETED'),
(10, 15, '2023-09-02 13:00:00', 83.0, 'COMPLETED'),

-- Additional enrollment records for large data tracing demonstration
(11, 1, '2023-09-03 09:00:00', 87.0, 'COMPLETED'),
(11, 4, '2023-09-03 09:00:00', 91.0, 'COMPLETED'),
(12, 2, '2023-09-03 10:00:00', 79.5, 'COMPLETED'),
(12, 6, '2023-09-03 10:00:00', 84.0, 'COMPLETED'),
(13, 8, '2023-09-03 11:00:00', 93.5, 'COMPLETED'),
(13, 10, '2023-09-03 11:00:00', 88.0, 'COMPLETED'),
(14, 12, '2023-09-03 12:00:00', 81.5, 'COMPLETED'),
(14, 14, '2023-09-03 12:00:00', 86.0, 'COMPLETED'),
(15, 3, '2023-09-03 13:00:00', 89.5, 'COMPLETED'),
(15, 7, '2023-09-03 13:00:00', 92.0, 'COMPLETED');

-- View created data for verification
SELECT * FROM student_course_mappings ORDER BY student_id, course_id;

-- Statistical query to show course enrollment status
-- This query is used for OpenTelemetry tracing demonstration, showcasing complex query tracing capability
SELECT 
    course_id,
    COUNT(DISTINCT student_id) AS total_students,
    COUNT(DISTINCT CASE WHEN status = 'COMPLETED' THEN student_id END) AS completed_students,
    AVG(grade) AS average_grade
FROM student_course_mappings
GROUP BY course_id
ORDER BY course_id;
