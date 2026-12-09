<p align="center">
  <img src="src/web/assets/icon.svg" alt="Logo MeshCo3D" width="180">
</p>

# MeshCo3D

O MeshCo3D é um navegador desktop para Windows voltado à exploração de páginas web, identificação de recursos 3D, visualização de modelos e fluxos locais de captura e exportação.

> **Estado do projeto:** experimental. O aplicativo compila e inicia no ambiente Windows configurado, mas os fluxos completos de captura, conversão e rigging ainda não passaram por uma bateria integral de testes de regressão.

## Recursos

- Navegador desktop com abas, baseado no Microsoft Edge WebView2.
- Painel de captura de recursos detectados em páginas compatíveis.
- Visualizador 3D integrado e inspeção de modelos locais.
- Fluxos de processamento e exportação dos formatos 3D suportados.
- Armazenamento local de configurações, dados de rig e downloads.
- Manifesto SHA-256 da distribuição empacotada.

Os recursos e operações disponíveis dependem do site e da estrutura dos dados do modelo. Nem todo site ou arquivo é garantido.

## Tecnologias

- C# / Windows Forms
- .NET Framework 4.8
- Executável Windows x86 (32 bits)
- Microsoft Edge WebView2 Runtime
- Microsoft.Web.WebView2 1.0.2210.55
- Compilador Roslyn 5.12.0

## Executar a versão empacotada

1. Utilize um ambiente Windows compatível.
2. Instale o Microsoft Edge WebView2 Runtime: https://developer.microsoft.com/microsoft-edge/webview2/.
3. Mantenha toda a pasta dist junta; não separe o executável das DLLs, de assets, native ou dos recursos web.
4. Execute dist/MeshCo3D.exe.

O projeto utiliza .NET Framework 4.8. Os componentes correspondentes precisam estar disponíveis no computador.

## Compilar o código-fonte

O repositório inclui as dependências WebView2 e o script de build. O ambiente de compilação também precisa de:

- Assemblies de referência do .NET Framework 4.8.
- Roslyn / Microsoft.Net.Compilers.Toolset 5.12.0, com csc.exe neste caminho:

    %USERPROFILE%\Documents\REA-3DBrowser-analysis\tools\Roslyn\package\tasks\net472\csc.exe

Na raiz do repositório, execute:

    powershell -ExecutionPolicy Bypass -File .\tools\build.ps1

Para compilar em uma pasta de staging:

    powershell -ExecutionPolicy Bypass -File .\tools\build.ps1 -OutputDirectory .\build-output

O script valida a arquitetura PE x86, copia os arquivos necessários e gera manifest-sha256.csv. A compilação não abre o aplicativo automaticamente.

## Estrutura do repositório

| Caminho | Finalidade |
|---|---|
| src/desktop/ | Aplicativo desktop em C# |
| src/web/ | Página inicial, painel de captura, visualizador e recursos web |
| dependencies/ | Dependências gerenciadas e nativas do WebView2 |
| tools/ | Ferramentas de compilação |
| docs/ | Notas públicas de build, arquitetura, origem e segurança |
| dist/ | Aplicativo empacotado e manifesto SHA-256 |
| models/ | Pasta local para modelos e downloads; arquivos do usuário não são incluídos |

## Armazenamento de dados e privacidade

O MeshCo3D armazena dados do aplicativo localmente em:

    %LOCALAPPDATA%\MeshCo3D\

Esse local pode conter configurações, dados de rig salvos, logs e o perfil de navegação WebView2. O perfil pode conter cookies, histórico, conteúdo em cache, armazenamento local e outros dados dos sites visitados.

O MeshCo3D é um navegador: ao acessar um site, esse site recebe as requisições de rede e as informações normais associadas à visita. O aplicativo não elimina as práticas de coleta dos sites de terceiros.

Os logs tentam mascarar padrões comuns de credenciais e remover parâmetros de consulta das URLs, mas nenhuma sanitização automática garante a remoção de todo dado sensível. Revise os logs antes de compartilhá-los.

Não publique nem envie ao Git perfis do navegador, cookies, configurações, logs, modelos baixados, capturas, screenshots, builds locais ou credenciais. O .gitignore exclui locais comuns de dados e arquivos temporários.

Consulte SECURITY.md, COPYRIGHT.md e docs/PROVENANCE.md.

## Direitos autorais e licença

Copyright © 2026 eiisrael. Todos os direitos reservados sobre as contribuições originais ao MeshCo3D.

A visibilidade pública deste repositório não concede, por si só, permissão para copiar, modificar, redistribuir ou sublicenciar o conteúdo. Nenhuma licença open source é concedida enquanto não houver um arquivo LICENSE. Bibliotecas, marcas e materiais de terceiros continuam sujeitos aos respectivos direitos e licenças.

A base contém material reconstruído e adaptado de uma distribuição anterior de navegador 3D. Consulte docs/PROVENANCE.md. Este aviso de direitos autorais não reivindica a propriedade de materiais de terceiros ou da base original.