"# sufficit-apiclient" 

> **Worktrees (padrão Sufficit):** toda árvore de trabalho deste projeto (humanos ou agentes de IA) deve ser criada dentro da pasta do próprio projeto: `git worktree add .worktrees/<nome>`. A pasta `.worktrees/` é ignorada pelo git (`.gitignore` → `**/.worktrees/`) e nunca deve ser versionada ou criada fora da raiz do repositório.

## Fork Sufficit do Pomelo

O `Pomelo.EntityFrameworkCore.MySql` 10.0.1 é o fork da Sufficit e não existe no nuget.org.
O pacote está versionado em `pkg/` e o `nuget.config` deste repositório já aponta para ele.
Versões e uso com projetos lado a lado: [guia do fork](https://github.com/sufficit/sufficit-endpoints/blob/main/docs/operations/POMELO-FORK.md).
