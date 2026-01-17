@echo off
setlocal EnableExtensions

echo Stopping all microservices...

taskkill /F /FI "WINDOWTITLE eq StudentCourseRegistrationConsumer*" /T
taskkill /F /FI "WINDOWTITLE eq Course Api Service (HTTPS)*" /T
taskkill /F /FI "WINDOWTITLE eq Student Api Service (HTTPS)*" /T

echo Done.