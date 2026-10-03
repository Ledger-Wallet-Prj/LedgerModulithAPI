.PHONY: tools \
	identity-migration identity-migration-remove identity-db \
	wallet-migration wallet-migration-remove wallet-db \
	migrations migrations-remove databases

# Environment
ENV_FILE := .env.dev

ifneq (,$(wildcard $(ENV_FILE)))
	include $(ENV_FILE)
	export
else
	$(error $(ENV_FILE) not found)
endif

# Dotnet tools
export PATH := $(PATH):$(HOME)/.dotnet/tools

HOST_PROJECT := src/Host/src/Host.csproj

IDENTITY_PROJECT := src/Modules/Identity/src/Identity.csproj
IDENTITY_CONTEXT := IdentityContext
IDENTITY_MIGRATIONS := Data/Migrations

WALLET_PROJECT := src/Modules/Wallet/src/Wallet.csproj
WALLET_CONTEXT := WalletContext
WALLET_MIGRATIONS := Data/Migrations


# Install/update EF CLI
tools:
	dotnet tool update --global dotnet-ef


# Identity
identity-migration:
ifndef MIGRATION
	$(error MIGRATION is required. Usage: make identity-migration MIGRATION=InitialCreate)
endif
	dotnet ef migrations add $(MIGRATION) \
		--project $(IDENTITY_PROJECT) \
		--startup-project $(HOST_PROJECT) \
		--context $(IDENTITY_CONTEXT) \
		--output-dir $(IDENTITY_MIGRATIONS)

identity-migration-remove:
	dotnet ef migrations remove \
		--project $(IDENTITY_PROJECT) \
		--startup-project $(HOST_PROJECT) \
		--context $(IDENTITY_CONTEXT)

identity-db:
	dotnet ef database update \
		--project $(IDENTITY_PROJECT) \
		--startup-project $(HOST_PROJECT) \
		--context $(IDENTITY_CONTEXT)


# Wallet
wallet-migration:
ifndef MIGRATION
	$(error MIGRATION is required. Usage: make wallet-migration MIGRATION=InitialCreate)
endif
	dotnet ef migrations add $(MIGRATION) \
		--project $(WALLET_PROJECT) \
		--startup-project $(HOST_PROJECT) \
		--context $(WALLET_CONTEXT) \
		--output-dir $(WALLET_MIGRATIONS)

wallet-migration-remove:
	dotnet ef migrations remove \
		--project $(WALLET_PROJECT) \
		--startup-project $(HOST_PROJECT) \
		--context $(WALLET_CONTEXT)

wallet-db:
	dotnet ef database update \
		--project $(WALLET_PROJECT) \
		--startup-project $(HOST_PROJECT) \
		--context $(WALLET_CONTEXT)


# Run migrations for all modules
migrations:
ifndef MIGRATION
	$(error MIGRATION is required. Usage: make migrations MIGRATION=InitialCreate)
endif
	$(MAKE) identity-migration MIGRATION=$(MIGRATION)
	$(MAKE) wallet-migration MIGRATION=$(MIGRATION)

# Remove latest migration from all modules
migrations-remove:
	$(MAKE) identity-migration-remove
	$(MAKE) wallet-migration-remove


# Update all databases
databases: identity-db wallet-db
