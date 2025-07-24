@echo off
rem Clear the screen
cls
rem Set the code page to UTF-8
chcp 65001

rem Set the window title to the second argument followed by '-host'
title %2-host
rem Print the same title to the console
@echo %2-host

rem Change directory to the specified service folder
cd .\services\%1

rem Check the third argument and jump to the corresponding label
if '%3' equ '--publish' goto publish
if '%3' equ '--watchrun' goto watchrun
if '%3' equ '--run' goto run
if '%3' equ '--restore' goto restore
if '%3' equ '--ef-u' goto efu
rem If no third argument is provided, default to 'run'
if '%3' equ '' goto run
rem Exit the script if none of the conditions are met
exit

:publish
rem Publish the project in Release mode to the specified output folder without using the cache or restoring packages
dotnet publish -c Release -o .\services\Publish\%2 --no-cache --no-restore
rem Copy the Dockerfile to the publish output directory
copy Dockerfile .\services\Publish\%2\Dockerfile
exit

:run
rem Run the project
dotnet run 
exit

:watchrun
rem Run the project with file watching enabled, skipping the restore step
dotnet watch run --no-restore
exit

:restore
rem Restore the project's dependencies
dotnet restore
exit

:efu
rem Update the database using Entity Framework migrations
dotnet ef database update
exit
