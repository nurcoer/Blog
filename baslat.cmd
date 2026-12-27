@echo off
rem Gelistirme: API (5080) ve arayuz (4200) ayri pencerelerde acilir.
cd /d "%~dp0"
if not exist frontend\node_modules call npm install --prefix frontend
start "Blog API" dotnet run --project backend\Blog.Api
cd frontend
start "Blog Web" cmd /k npx ng serve --open