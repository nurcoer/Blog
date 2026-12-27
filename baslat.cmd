@echo off
rem Gelistirme: API (5080) ve arayuz (4200) ayri pencerelerde acilir.
cd /d "%~dp0"
if not exist frontend\node_modules call npm install --prefix frontend
start "NurBlog API" dotnet run --project backend\NurBlog.Api
cd frontend
start "NurBlog Web" cmd /k npx ng serve --open