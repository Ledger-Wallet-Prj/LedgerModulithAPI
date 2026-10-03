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
# migrate identity database
make identity-migration MIGRATION=<Migration-name>

# update idenntity database
make identity-db

make wallet-migration MIGRATION=<Migration-name>
make wallet-db


# migrate all database
make migrations MIGRATION=InitialCreate

# update all databases
make databases
```