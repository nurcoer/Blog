@echo off
rem Tek uygulama halinde "yayin" klasorune derler.
cd /d "%~dp0"
pushd frontend
if not exist node_modules call npm install
call npx ng build || exit /b 1
popd
dotnet publish backend\NurBlog.Api -c Release -o yayin || exit /b 1
robocopy frontend\dist\nurblog-web\browser yayin\wwwroot /MIR /NJH /NJS /NFL /NDL
if errorlevel 8 exit /b 1
echo Hazir: yayin klasoru
exit /b 0