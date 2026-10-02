# Project Name

A brief description of what this project does and who it is for.

## Features

- Feature 1
- Feature 2

## Getting Started

### Prerequisites

List any software needed before installation:
- Example: `git`, `docker`

### Installation

```bash
dotnet tool install --global dotnet-ef
     
export PATH="$PATH:$HOME/.dotnet/tools"

export PostgresOptions__Identity__ConnectionString="Host=localhost;Port=5433;Database=identity_db;Username=identity_user;Password=1234"

dotnet ef migrations add InitialCreate \                                                                                                                                                   
  --project src/Modules/Identity/src/Identity.csproj \                                                                                                                                 
  --startup-project src/Host/src/Host.csproj \                                                                                                                                         
  --context IdentityContext \                                                                                                                                                          
  --output-dir Data/Migrations
  
dotnet ef database update \
  --project src/Modules/Identity/src/Identity.csproj \
  --startup-project src/Host/src/Host.csproj \
  --context IdentityContext
```