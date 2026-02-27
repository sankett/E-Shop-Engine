# ==============================================================================
# E-Shop-Engine Build System
# ==============================================================================
#
# Two build targets:
#   be  →  .NET 8 microservices  (src/EShopMigration.sln + Docker Compose)
#   fe  →  ASP.NET MVC website   (E-Shop-Engine.sln)
#
# Requires: dotnet ≥ 8, docker, docker compose

.DEFAULT_GOAL := _default

# ------------------------------------------------------------------------------
# Paths
# ------------------------------------------------------------------------------
BE_SLN          := src/EShopMigration.sln
FE_SLN          := E-Shop-Engine.sln
FE_PROJECT      := E-Shop-Engine.Website/E-Shop-Engine.Website.csproj
DOCKER_COMPOSE  := src/docker-compose.yml
ARTIFACTS_DIR   := artifacts

# ------------------------------------------------------------------------------
# Flags (override from command line: make build BUILD_CONFIG=Debug)
# ------------------------------------------------------------------------------
BUILD_CONFIG    ?= Release
DOTNET_TEST_ARGS ?= --logger trx --results-directory $(ARTIFACTS_DIR)/test-results
DOTNET_PUBLISH_ARGS ?= -c $(BUILD_CONFIG) --no-restore

# ------------------------------------------------------------------------------
# Colour helpers (no-op when stdout is not a tty)
# ------------------------------------------------------------------------------
_BOLD  := $(shell tput bold 2>/dev/null)
_RESET := $(shell tput sgr0 2>/dev/null)
_CYAN  := $(shell tput setaf 6 2>/dev/null)
_GREEN := $(shell tput setaf 2 2>/dev/null)
_YELLOW:= $(shell tput setaf 3 2>/dev/null)

log = @printf '%s%-12s%s %s\n' "$(_CYAN)$(_BOLD)" "[$1]" "$(_RESET)" "$2"

# ==============================================================================
# Default target
# ==============================================================================
_default: clean all

# ==============================================================================
# help
# ==============================================================================
.PHONY: help
help:
	@printf '\n%sE-Shop-Engine build system%s\n\n' "$(_BOLD)" "$(_RESET)"
	@printf 'Syntax\n'
	@printf '  make [<command(s)>]\n\n'
	@printf 'Commands\n'
	@printf '  %-14s %s\n' 'clean*'    'Clean up build artifacts and caches'
	@printf '  %-14s %s\n' 'init*'     'Initialize the build environment'
	@printf '  %-14s %s\n' 'lint*'     'Run linters'
	@printf '  %-14s %s\n' 'test*'     'Run tests'
	@printf '  %-14s %s\n' 'secscan*'  'Run security scanning'
	@printf '  %-14s %s\n' 'build*'    'Build and release'
	@printf '  %-14s %s\n' 'run**'     'Start the application'
	@printf '  %-14s %s\n' '  run-be'  'Backend microservices via Docker Compose'
	@printf '  %-14s %s\n' '  run-fe'  'Frontend website via dotnet run'
	@printf '  %-14s %s\n' 'deps*'     'Update dependencies'
	@printf '  %-14s %s\n' 'format*'   'Format source code'
	@printf '  %-14s %s\n' 'batchfile' 'Generate a Windows make.bat out of this Makefile'
	@printf '  %-14s %s\n' 'help'      'Display this message'
	@printf '  %-14s %s\n' 'all*'      'Execute init, lint, test, secscan, and build commands'
	@printf '  %-14s %s\n' '[default]' 'Execute clean and all commands'
	@printf '\n'
	@printf 'Commands marked with * support suffixes to specify target components\n'
	@printf '  %-8s %s\n' '-be' 'backend only  (.NET 8 microservices)'
	@printf '  %-8s %s\n' '-fe' 'frontend only (ASP.NET MVC website)'
	@printf '\n'
	@printf 'For example\n'
	@printf '  %-18s %s\n' 'clean'    'Clean all build artifacts and caches'
	@printf '  %-18s %s\n' 'clean-be' 'Clean only backend'
	@printf '  %-18s %s\n' 'clean-fe' 'Clean only frontend'
	@printf '\n'
	@printf 'Commands marked with ** require a suffix.\n\n'

# ==============================================================================
# all
# ==============================================================================
.PHONY: all all-be all-fe
all: init lint test secscan build

all-be: init-be lint-be test-be secscan-be build-be

all-fe: init-fe lint-fe test-fe secscan-fe build-fe

# ==============================================================================
# clean   — remove dotnet build output and published artifacts
# ==============================================================================
.PHONY: clean clean-be clean-fe
clean: clean-be clean-fe
	$(call log,clean,removing artifacts directory)
	@rm -rf $(ARTIFACTS_DIR)

clean-be:
	$(call log,clean-be,dotnet clean backend solution)
	@dotnet clean $(BE_SLN) -c $(BUILD_CONFIG) --nologo -v minimal
	$(call log,clean-be,removing backend bin/obj folders)
	@find src -type d \( -name bin -o -name obj \) -exec rm -rf {} + 2>/dev/null; true

clean-fe:
	$(call log,clean-fe,dotnet clean frontend solution)
	@dotnet clean $(FE_SLN) --nologo -v minimal
	$(call log,clean-fe,removing frontend bin/obj folders)
	@find E-Shop-Engine.* -type d \( -name bin -o -name obj \) -exec rm -rf {} + 2>/dev/null; true

# ==============================================================================
# init   — restore NuGet packages (and install dotnet tools if manifest exists)
# ==============================================================================
.PHONY: init init-be init-fe
init: init-be init-fe

init-be:
	$(call log,init-be,restoring NuGet packages for backend)
	@dotnet restore $(BE_SLN) --locked-mode 2>/dev/null || dotnet restore $(BE_SLN)
	@if [ -f .config/dotnet-tools.json ]; then \
		$(call log,init-be,restoring dotnet tool manifest); \
		dotnet tool restore; \
	fi

init-fe:
	$(call log,init-fe,restoring NuGet packages for frontend)
	@dotnet restore $(FE_SLN)

# ==============================================================================
# lint   — static analysis with dotnet format (check-only, no writes)
#          Falls back gracefully for legacy .NET Framework projects.
# ==============================================================================
.PHONY: lint lint-be lint-fe
lint: lint-be lint-fe

lint-be:
	$(call log,lint-be,running dotnet format --verify-no-changes on backend)
	@dotnet format $(BE_SLN) --verify-no-changes --no-restore

lint-fe:
	$(call log,lint-fe,running dotnet format --verify-no-changes on frontend)
	@dotnet format $(FE_SLN) --verify-no-changes --no-restore 2>/dev/null \
		|| echo "$(_YELLOW)[lint-fe] dotnet format skipped – legacy project may need SDK-style csproj$(_RESET)"

# ==============================================================================
# test   — run all unit / integration tests; output TRX + coverage
# ==============================================================================
.PHONY: test test-be test-fe
test: test-be test-fe

test-be:
	$(call log,test-be,running backend tests)
	@mkdir -p $(ARTIFACTS_DIR)/test-results
	@dotnet test $(BE_SLN) $(DOTNET_TEST_ARGS) \
		--collect:"XPlat Code Coverage" \
		--results-directory $(ARTIFACTS_DIR)/test-results/be \
		--no-restore \
		-c $(BUILD_CONFIG)

test-fe:
	$(call log,test-fe,running frontend tests)
	@mkdir -p $(ARTIFACTS_DIR)/test-results
	@dotnet test $(FE_SLN) $(DOTNET_TEST_ARGS) \
		--results-directory $(ARTIFACTS_DIR)/test-results/fe \
		-c $(BUILD_CONFIG)

# ==============================================================================
# secscan — vulnerability audit via dotnet list package --vulnerable
#           and (if trivy is present) Docker image scan
# ==============================================================================
.PHONY: secscan secscan-be secscan-fe
secscan: secscan-be secscan-fe

secscan-be:
	$(call log,secscan-be,checking NuGet packages for known vulnerabilities)
	@dotnet list $(BE_SLN) package --vulnerable --include-transitive 2>&1 | tee $(ARTIFACTS_DIR)/secscan-be.txt; \
		grep -q "has the following vulnerable packages" $(ARTIFACTS_DIR)/secscan-be.txt \
		&& (echo "$(_YELLOW)Vulnerable packages found – review secscan-be.txt$(_RESET)"; exit 1) \
		|| echo "$(_GREEN)No vulnerable NuGet packages found in backend$(_RESET)"
	@if command -v trivy >/dev/null 2>&1; then \
		$(call log,secscan-be,scanning Docker images with trivy); \
		docker-compose -f $(DOCKER_COMPOSE) config --images \
			| xargs -I{} trivy image --exit-code 1 --severity HIGH,CRITICAL {}; \
	fi

secscan-fe:
	$(call log,secscan-fe,checking NuGet packages for known vulnerabilities)
	@mkdir -p $(ARTIFACTS_DIR)
	@dotnet list $(FE_SLN) package --vulnerable --include-transitive 2>&1 | tee $(ARTIFACTS_DIR)/secscan-fe.txt; \
		grep -q "has the following vulnerable packages" $(ARTIFACTS_DIR)/secscan-fe.txt \
		&& (echo "$(_YELLOW)Vulnerable packages found – review secscan-fe.txt$(_RESET)"; exit 1) \
		|| echo "$(_GREEN)No vulnerable NuGet packages found in frontend$(_RESET)"

# ==============================================================================
# build  — compile and publish release artefacts
#   be   → dotnet publish each microservice → artifacts/backend/<service>/
#   fe   → dotnet publish ASP.NET website   → artifacts/frontend/
# ==============================================================================
.PHONY: build build-be build-fe
build: build-be build-fe

build-be:
	$(call log,build-be,building backend microservices)
	@dotnet build $(BE_SLN) -c $(BUILD_CONFIG) --no-restore --nologo
	$(call log,build-be,publishing backend services to $(ARTIFACTS_DIR)/backend)
	@for svc in ApiGateway CatalogService CartService OrderService IdentityService PaymentService SettingsService; do \
		echo "  → publishing $$svc"; \
		dotnet publish src/$$svc/$$svc.csproj \
			$(DOTNET_PUBLISH_ARGS) \
			-o $(ARTIFACTS_DIR)/backend/$$svc; \
	done
	$(call log,build-be,building Docker images via Compose)
	@docker-compose -f $(DOCKER_COMPOSE) build --parallel

build-fe:
	$(call log,build-fe,building frontend ASP.NET website)
	@dotnet build $(FE_SLN) -c $(BUILD_CONFIG) --nologo
	$(call log,build-fe,publishing to $(ARTIFACTS_DIR)/frontend)
	@dotnet publish $(FE_PROJECT) \
		-c $(BUILD_CONFIG) \
		-o $(ARTIFACTS_DIR)/frontend \
		--nologo

# ==============================================================================
# run    — start services  (REQUIRES suffix: run-be or run-fe)
# ==============================================================================
.PHONY: run-be run-fe
run-be:
	$(call log,run-be,starting backend microservices with Docker Compose)
	@docker-compose -f $(DOCKER_COMPOSE) up --build

run-fe:
	$(call log,run-fe,starting frontend in dev server mode)
	@dotnet run --project $(FE_PROJECT) --configuration Debug \
		--launch-profile "E-Shop-Engine.Website"

# Guard: bare 'run' is not supported
.PHONY: run
run:
	@echo "Error: 'run' requires a suffix.  Use run-be or run-fe." >&2; exit 1

# ==============================================================================
# deps   — report outdated packages (interactive update requires IDE/CLI)
# ==============================================================================
.PHONY: deps deps-be deps-fe
deps: deps-be deps-fe

deps-be:
	$(call log,deps-be,listing outdated NuGet packages in backend)
	@dotnet list $(BE_SLN) package --outdated

deps-fe:
	$(call log,deps-fe,listing outdated NuGet packages in frontend)
	@dotnet list $(FE_SLN) package --outdated

# ==============================================================================
# format — auto-format source with dotnet format
# ==============================================================================
.PHONY: format format-be format-fe
format: format-be format-fe

format-be:
	$(call log,format-be,formatting backend source with dotnet format)
	@dotnet format $(BE_SLN) --no-restore

format-fe:
	$(call log,format-fe,formatting frontend source with dotnet format)
	@dotnet format $(FE_SLN) --no-restore 2>/dev/null \
		|| echo "$(_YELLOW)[format-fe] dotnet format skipped – legacy project may need SDK-style csproj$(_RESET)"

# ==============================================================================
# batchfile — generate make.bat for Windows environments without make
# ==============================================================================
.PHONY: batchfile
batchfile:
	$(call log,batchfile,generating make.bat)
	@printf '@echo off\nsetlocal enabledelayedexpansion\n\n' > make.bat
	@printf 'REM Auto-generated by: make batchfile\nREM Edit Makefile, then re-run make batchfile\n\n' >> make.bat
	@printf 'set BE_SLN=src\\EShopMigration.sln\n' >> make.bat
	@printf 'set FE_SLN=E-Shop-Engine.sln\n' >> make.bat
	@printf 'set FE_PROJECT=E-Shop-Engine.Website\\E-Shop-Engine.Website.csproj\n' >> make.bat
	@printf 'set DOCKER_COMPOSE=src\\docker-compose.yml\n' >> make.bat
	@printf 'set BUILD_CONFIG=Release\n' >> make.bat
	@printf 'set ARTIFACTS_DIR=artifacts\n\n' >> make.bat
	@printf 'if "%%1"=="" goto _default\n' >> make.bat
	@printf 'goto %%1\n\n' >> make.bat
	@printf ':_default\ncall %%0 clean\ncall %%0 all\ngoto :eof\n\n' >> make.bat
	@printf ':all\ncall %%0 init\ncall %%0 lint\ncall %%0 test\ncall %%0 secscan\ncall %%0 build\ngoto :eof\n\n' >> make.bat
	@printf ':all-be\ncall %%0 init-be\ncall %%0 lint-be\ncall %%0 test-be\ncall %%0 secscan-be\ncall %%0 build-be\ngoto :eof\n\n' >> make.bat
	@printf ':all-fe\ncall %%0 init-fe\ncall %%0 lint-fe\ncall %%0 test-fe\ncall %%0 secscan-fe\ncall %%0 build-fe\ngoto :eof\n\n' >> make.bat
	@printf ':clean\ncall %%0 clean-be\ncall %%0 clean-fe\nif exist %%ARTIFACTS_DIR%% rmdir /s /q %%ARTIFACTS_DIR%%\ngoto :eof\n\n' >> make.bat
	@printf ':clean-be\ndotnet clean %%BE_SLN%% -c %%BUILD_CONFIG%% --nologo\ngoto :eof\n\n' >> make.bat
	@printf ':clean-fe\ndotnet clean %%FE_SLN%% --nologo\ngoto :eof\n\n' >> make.bat
	@printf ':init\ncall %%0 init-be\ncall %%0 init-fe\ngoto :eof\n\n' >> make.bat
	@printf ':init-be\ndotnet restore %%BE_SLN%%\ngoto :eof\n\n' >> make.bat
	@printf ':init-fe\ndotnet restore %%FE_SLN%%\ngoto :eof\n\n' >> make.bat
	@printf ':lint\ncall %%0 lint-be\ncall %%0 lint-fe\ngoto :eof\n\n' >> make.bat
	@printf ':lint-be\ndotnet format %%BE_SLN%% --verify-no-changes --no-restore\ngoto :eof\n\n' >> make.bat
	@printf ':lint-fe\ndotnet format %%FE_SLN%% --verify-no-changes --no-restore\ngoto :eof\n\n' >> make.bat
	@printf ':test\ncall %%0 test-be\ncall %%0 test-fe\ngoto :eof\n\n' >> make.bat
	@printf ':test-be\ndotnet test %%BE_SLN%% --logger trx --no-restore -c %%BUILD_CONFIG%%\ngoto :eof\n\n' >> make.bat
	@printf ':test-fe\ndotnet test %%FE_SLN%% --logger trx -c %%BUILD_CONFIG%%\ngoto :eof\n\n' >> make.bat
	@printf ':secscan\ncall %%0 secscan-be\ncall %%0 secscan-fe\ngoto :eof\n\n' >> make.bat
	@printf ':secscan-be\ndotnet list %%BE_SLN%% package --vulnerable --include-transitive\ngoto :eof\n\n' >> make.bat
	@printf ':secscan-fe\ndotnet list %%FE_SLN%% package --vulnerable --include-transitive\ngoto :eof\n\n' >> make.bat
	@printf ':build\ncall %%0 build-be\ncall %%0 build-fe\ngoto :eof\n\n' >> make.bat
	@printf ':build-be\ndotnet build %%BE_SLN%% -c %%BUILD_CONFIG%% --no-restore --nologo\ndocker-compose -f %%DOCKER_COMPOSE%% build\ngoto :eof\n\n' >> make.bat
	@printf ':build-fe\ndotnet build %%FE_SLN%% -c %%BUILD_CONFIG%% --nologo\ndotnet publish %%FE_PROJECT%% -c %%BUILD_CONFIG%% -o %%ARTIFACTS_DIR%%\\frontend --nologo\ngoto :eof\n\n' >> make.bat
	@printf ':run-be\ndocker-compose -f %%DOCKER_COMPOSE%% up --build\ngoto :eof\n\n' >> make.bat
	@printf ':run-fe\ndotnet run --project %%FE_PROJECT%% --configuration Debug\ngoto :eof\n\n' >> make.bat
	@printf ':deps\ncall %%0 deps-be\ncall %%0 deps-fe\ngoto :eof\n\n' >> make.bat
	@printf ':deps-be\ndotnet list %%BE_SLN%% package --outdated\ngoto :eof\n\n' >> make.bat
	@printf ':deps-fe\ndotnet list %%FE_SLN%% package --outdated\ngoto :eof\n\n' >> make.bat
	@printf ':format\ncall %%0 format-be\ncall %%0 format-fe\ngoto :eof\n\n' >> make.bat
	@printf ':format-be\ndotnet format %%BE_SLN%% --no-restore\ngoto :eof\n\n' >> make.bat
	@printf ':format-fe\ndotnet format %%FE_SLN%% --no-restore\ngoto :eof\n\n' >> make.bat
	@printf ':help\necho E-Shop-Engine build system\necho.\necho Syntax\necho   make.bat [command]\necho.\necho Commands: clean clean-be clean-fe init init-be init-fe lint lint-be lint-fe\necho           test test-be test-fe secscan secscan-be secscan-fe\necho           build build-be build-fe run-be run-fe deps deps-be deps-fe\necho           format format-be format-fe help all all-be all-fe\ngoto :eof\n' >> make.bat
	@echo "Generated make.bat"
