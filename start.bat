@echo off
setlocal EnableExtensions

dotnet build -c Debug
if errorlevel 1 exit /b 1

start "StudentCourseRegistrationConsumer" cmd.exe /k "title StudentCourseRegistrationConsumer && cd /d StudentCourseRegistrationConsumer && dotnet run --no-build"

start "Course Api Service (HTTPS)" cmd.exe /k "title Course Api Service (HTTPS) && cd /d CourseApi && dotnet run --no-build --launch-profile https"

start "Student Api Service (HTTPS)" cmd.exe /k "title Student Api Service (HTTPS) && cd /d StudentApi && dotnet run --no-build --launch-profile https"