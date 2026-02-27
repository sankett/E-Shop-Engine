# ==============================================================================
# E-Shop-Engine Build System
# ==============================================================================
#
# Two build targets:
#   be  →  .NET 8 microservices  (src/EShopMigration.sln + Docker Compose)
#   fe  →  ASP.NET MVC website   (E-Shop-Engine.sln)
#
# Build logic lives in build.cake (C#).
# This Makefile is a thin wrapper — all targets delegate to: dotnet cake
#
# Requires: dotnet ≥ 8, docker, docker compose
# Cake is installed automatically via: make init  (dotnet tool restore)

.DEFAULT_GOAL := _default

# ------------------------------------------------------------------------------
# Flags (override: make build BUILD_CONFIG=Debug)
# ------------------------------------------------------------------------------
BUILD_CONFIG ?= Release
CAKE         := dotnet cake --config=$(BUILD_CONFIG)

# ------------------------------------------------------------------------------
# Colour helpers (no-op when stdout is not a tty)
# ------------------------------------------------------------------------------
_BOLD  := $(shell tput bold 2>/dev/null)
_RESET := $(shell tput sgr0 2>/dev/null)
_CYAN  := $(shell tput setaf 6 2>/dev/null)

log = @printf '%s%-12s%s %s\n' "$(_CYAN)$(_BOLD)" "[$1]" "$(_RESET)" "$2"

# ==============================================================================
# Default
# ==============================================================================
_default: clean all

# ==============================================================================
# help  — self-contained, no Cake required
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
	@printf 'Commands marked with ** require a suffix.\n'
	@printf '\nBuild engine: %sbuild.cake%s (Cake for .NET)\n\n' "$(_BOLD)" "$(_RESET)"

# ==============================================================================
# all
# ==============================================================================
.PHONY: all all-be all-fe
all:    ; @$(CAKE) --target=All
all-be: ; @$(CAKE) --target=All-BE
all-fe: ; @$(CAKE) --target=All-FE

# ==============================================================================
# clean
# ==============================================================================
.PHONY: clean clean-be clean-fe
clean:    ; @$(CAKE) --target=Clean
clean-be: ; @$(CAKE) --target=Clean-BE
clean-fe: ; @$(CAKE) --target=Clean-FE

# ==============================================================================
# init  — dotnet tool restore first so Cake is available, then delegate
# ==============================================================================
.PHONY: init init-be init-fe
init:
	$(call log,init,restoring dotnet tool manifest)
	@dotnet tool restore
	@$(CAKE) --target=Init

init-be:
	$(call log,init-be,restoring dotnet tool manifest)
	@dotnet tool restore
	@$(CAKE) --target=Init-BE

init-fe:
	$(call log,init-fe,restoring dotnet tool manifest)
	@dotnet tool restore
	@$(CAKE) --target=Init-FE

# ==============================================================================
# lint
# ==============================================================================
.PHONY: lint lint-be lint-fe
lint:    ; @$(CAKE) --target=Lint
lint-be: ; @$(CAKE) --target=Lint-BE
lint-fe: ; @$(CAKE) --target=Lint-FE

# ==============================================================================
# test
# ==============================================================================
.PHONY: test test-be test-fe
test:    ; @$(CAKE) --target=Test
test-be: ; @$(CAKE) --target=Test-BE
test-fe: ; @$(CAKE) --target=Test-FE

# ==============================================================================
# secscan
# ==============================================================================
.PHONY: secscan secscan-be secscan-fe
secscan:    ; @$(CAKE) --target=SecScan
secscan-be: ; @$(CAKE) --target=SecScan-BE
secscan-fe: ; @$(CAKE) --target=SecScan-FE

# ==============================================================================
# build
# ==============================================================================
.PHONY: build build-be build-fe
build:    ; @$(CAKE) --target=Build
build-be: ; @$(CAKE) --target=Build-BE
build-fe: ; @$(CAKE) --target=Build-FE

# ==============================================================================
# run  (requires suffix)
# ==============================================================================
.PHONY: run run-be run-fe
run-be: ; @$(CAKE) --target=Run-BE
run-fe: ; @$(CAKE) --target=Run-FE
run:
	@echo "Error: 'run' requires a suffix.  Use run-be or run-fe." >&2; exit 1

# ==============================================================================
# deps
# ==============================================================================
.PHONY: deps deps-be deps-fe
deps:    ; @$(CAKE) --target=Deps
deps-be: ; @$(CAKE) --target=Deps-BE
deps-fe: ; @$(CAKE) --target=Deps-FE

# ==============================================================================
# format
# ==============================================================================
.PHONY: format format-be format-fe
format:    ; @$(CAKE) --target=Format
format-be: ; @$(CAKE) --target=Format-BE
format-fe: ; @$(CAKE) --target=Format-FE

# ==============================================================================
# batchfile — generate make.bat for Windows (delegates to dotnet cake)
# ==============================================================================
.PHONY: batchfile
batchfile:
	$(call log,batchfile,generating make.bat)
	@printf '@echo off\nsetlocal enabledelayedexpansion\n\n' > make.bat
	@printf 'REM Auto-generated by: make batchfile\nREM Edit build.cake, then re-run make batchfile\n\n' >> make.bat
	@printf 'set BUILD_CONFIG=Release\n' >> make.bat
	@printf 'set CAKE=dotnet cake --config=%%BUILD_CONFIG%%\n\n' >> make.bat
	@printf 'if "%%1"=="" goto _default\n' >> make.bat
	@printf 'goto %%1\n\n' >> make.bat
	@printf ':_default\ncall %%0 clean\ncall %%0 all\ngoto :eof\n\n' >> make.bat
	@printf ':all\n%%CAKE%% --target=All\ngoto :eof\n\n' >> make.bat
	@printf ':all-be\n%%CAKE%% --target=All-BE\ngoto :eof\n\n' >> make.bat
	@printf ':all-fe\n%%CAKE%% --target=All-FE\ngoto :eof\n\n' >> make.bat
	@printf ':clean\n%%CAKE%% --target=Clean\ngoto :eof\n\n' >> make.bat
	@printf ':clean-be\n%%CAKE%% --target=Clean-BE\ngoto :eof\n\n' >> make.bat
	@printf ':clean-fe\n%%CAKE%% --target=Clean-FE\ngoto :eof\n\n' >> make.bat
	@printf ':init\ndotnet tool restore\n%%CAKE%% --target=Init\ngoto :eof\n\n' >> make.bat
	@printf ':init-be\ndotnet tool restore\n%%CAKE%% --target=Init-BE\ngoto :eof\n\n' >> make.bat
	@printf ':init-fe\ndotnet tool restore\n%%CAKE%% --target=Init-FE\ngoto :eof\n\n' >> make.bat
	@printf ':lint\n%%CAKE%% --target=Lint\ngoto :eof\n\n' >> make.bat
	@printf ':lint-be\n%%CAKE%% --target=Lint-BE\ngoto :eof\n\n' >> make.bat
	@printf ':lint-fe\n%%CAKE%% --target=Lint-FE\ngoto :eof\n\n' >> make.bat
	@printf ':test\n%%CAKE%% --target=Test\ngoto :eof\n\n' >> make.bat
	@printf ':test-be\n%%CAKE%% --target=Test-BE\ngoto :eof\n\n' >> make.bat
	@printf ':test-fe\n%%CAKE%% --target=Test-FE\ngoto :eof\n\n' >> make.bat
	@printf ':secscan\n%%CAKE%% --target=SecScan\ngoto :eof\n\n' >> make.bat
	@printf ':secscan-be\n%%CAKE%% --target=SecScan-BE\ngoto :eof\n\n' >> make.bat
	@printf ':secscan-fe\n%%CAKE%% --target=SecScan-FE\ngoto :eof\n\n' >> make.bat
	@printf ':build\n%%CAKE%% --target=Build\ngoto :eof\n\n' >> make.bat
	@printf ':build-be\n%%CAKE%% --target=Build-BE\ngoto :eof\n\n' >> make.bat
	@printf ':build-fe\n%%CAKE%% --target=Build-FE\ngoto :eof\n\n' >> make.bat
	@printf ':run-be\n%%CAKE%% --target=Run-BE\ngoto :eof\n\n' >> make.bat
	@printf ':run-fe\n%%CAKE%% --target=Run-FE\ngoto :eof\n\n' >> make.bat
	@printf ':deps\n%%CAKE%% --target=Deps\ngoto :eof\n\n' >> make.bat
	@printf ':deps-be\n%%CAKE%% --target=Deps-BE\ngoto :eof\n\n' >> make.bat
	@printf ':deps-fe\n%%CAKE%% --target=Deps-FE\ngoto :eof\n\n' >> make.bat
	@printf ':format\n%%CAKE%% --target=Format\ngoto :eof\n\n' >> make.bat
	@printf ':format-be\n%%CAKE%% --target=Format-BE\ngoto :eof\n\n' >> make.bat
	@printf ':format-fe\n%%CAKE%% --target=Format-FE\ngoto :eof\n\n' >> make.bat
	@printf ':help\necho E-Shop-Engine build system\necho.\necho Syntax\necho   make.bat [command]\necho.\necho Commands: clean clean-be clean-fe init init-be init-fe lint lint-be lint-fe\necho           test test-be test-fe secscan secscan-be secscan-fe\necho           build build-be build-fe run-be run-fe deps deps-be deps-fe\necho           format format-be format-fe help all all-be all-fe\necho.\necho Build engine: build.cake (Cake for .NET)\ngoto :eof\n' >> make.bat
	@echo "Generated make.bat"
