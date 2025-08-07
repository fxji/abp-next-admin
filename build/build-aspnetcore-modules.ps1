/*************  ✨ Codeium Command 🌟  *************/
# COMMON PATHS 

# Get the path to the root of this repository
$rootFolder = (Get-Item -Path "./" -Verbose).FullName

# Get the path to the solution that contains all the .NET projects
$buildSolutionPath = Join-Path $rootFolder "../aspnet-core/"

# Change to the directory that contains the solution
Set-Location $buildSolutionPath

# Build the solution
dotnet build LINGYUN.MicroService.All.sln

# List of solutions used only in development mode
# This is a JSON file that contains a list of modules and their dependencies
$dependenciesFile = Join-Path $rootFolder "../build/modules.dependencies.json"

# Function to read a file
function ReadFile($path) {
    return (Get-Content -Raw -Encoding "UTF8" -Path "$path" )
}

# Function to read a JSON file
function ReadJsonFile($path) {
    $content = ReadFile $path
    return ConvertFrom-Json -InputObject $content
}

# Get the list of modules and their dependencies
$modules = (ReadJsonFile -path $dependenciesFile)

# Loop through each module
foreach ($module in $modules) {  
    # Loop through each dependency
    foreach ($dependencieRoot in $module.dependencies) {  
        # Loop through each file in the dependency
        foreach ($dependencie in $dependencieRoot.dependencies) {  
            # Get the path to the file
            $thisPath = Join-Path $rootFolder $dependencieRoot.depPath
            # Get the path to the module
            $modulePath = Join-Path $rootFolder $dependencieRoot.path
            # Print the path to the file
            Write-host $thisPath
            # If the module doesn't exist, create it
            if (!(Test-Path $modulePath)) {
                New-Item -ItemType Directory -Force -Path $modulePath
            }
            # Copy the file to the module
            Copy-Item (Join-Path $thisPath $dependencie) -Destination $modulePath
        }
    }
}

/******  7e8e8048-85db-45da-82f4-07c1cc4e7195  *******/