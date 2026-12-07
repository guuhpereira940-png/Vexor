# VEXOR — Launcher de jogos

[English](README.md) · [Baixar versão mais recente](https://github.com/guuhpereira940-png/Vexor/releases/latest)

O VEXOR é um launcher independente para jogos e aplicativos Windows já instalados. Oferece biblioteca local persistente, perfis individuais, informações de hardware e gerenciamento opcional de runtimes. Não é loja, port, emulador ou distribuidor de jogos.

## Download

Abra [Releases](https://github.com/guuhpereira940-png/Vexor/releases/latest) e expanda **Assets**.

| Arquivo | Finalidade |
| --- | --- |
| Vexor-Setup-win-x64.exe | Recomendado: instala no perfil do usuário e cria atalho no Iniciar. |
| Vexor-Portable-win-x64.zip | Extraia e abra Vexor.exe sem instalar. |
| SHA256SUMS.txt | Verificação de integridade dos downloads. |

Windows 10/11 x64. O pacote inclui o runtime .NET Desktop, dispensando SDK ou instalação separada do .NET. A prévia **não tem assinatura Authenticode**. O Windows pode exibir um aviso. Verifique a origem e o hash antes de decidir executar; não desative proteções de segurança.

## Primeiros passos

1. Execute o instalador e confirme. Abra o VEXOR pelo Iniciar. Para fixá-lo, clique com o botão direito na entrada do menu e escolha Fixar em Iniciar.
2. Em **Biblioteca**, use **Adicionar jogo (+)** ou a lupa para localizar instalações Steam/Epic. Outras lojas podem ser adicionadas manualmente.
3. Selecione o executável real de um jogo instalado legalmente. A descoberta Steam identifica pastas; a Epic pode sugerir o executável registrado no manifesto. Confirme a seleção.
4. Confira o nome e diretório de trabalho sugeridos. Deixe os argumentos vazios, salvo quando precisar de opções oficialmente suportadas pelo jogo. A execução nativa é o padrão, sem runtime extra.
5. Clique em **Adicionar**, selecione o jogo e pressione o ícone de reprodução ou dê dois cliques. A engrenagem edita seu perfil, o histórico mostra processos encerrados e códigos de saída, e a lixeira remove apenas a entrada da biblioteca.
6. Altere o idioma em Preferências e reabra o VEXOR. O ícone de ajuda na Biblioteca abre o guia.

## Solução de problemas

- Jogo não abre: confira executável e diretório de trabalho, remova argumentos personalizados e tente iniciar pela loja oficial. O VEXOR não contorna autenticação, licenciamento ou DRM. Um processo pode abrir outro processo; código de saída zero não garante gameplay.
- Jogo não localizado: adicione manualmente pelo +. A descoberta apenas lê manifestos locais Steam/Epic e não baixa jogos.
- Runtime opcional: use somente software legal e compatível de fontes oficiais. O adaptador existente é separado dos perfis nativos e não funciona com qualquer jogo. O catálogo é informativo.
- Desempenho: Laboratório exibe telemetria de runtime disponível. O histórico nativo registra duração do processo e código de saída, não FPS.
- Atualizações: abra Atualizações ou Releases. Prévias sem assinatura exigem download manual. A instalação automática permanece limitada a MSI assinado, com digest e certificado do publicador configurado.
- Dados: biblioteca, preferências e histórico ficam em %LOCALAPPDATA%\Vexor, inclusive no modo portátil. Atualizações preservam esses arquivos.
- Verificar SHA-256: execute Get-FileHash -Algorithm SHA256 no PowerShell sobre o arquivo baixado e compare com SHA256SUMS.txt. Hash não substitui assinatura.

## Runtimes opcionais e privacidade

Os metadados públicos do [PortWatch VI](https://github.com/4lwayz/portwatch-vi) aparecem em Runtimes, com ordenação heurística baseada no hardware. Não garantem compatibilidade, legalidade ou desempenho. Limites da API GitHub desabilitam links não verificados. O catálogo não baixa nem executa binários automaticamente. O VEXOR não envia logs de hardware ou sessões; consultas públicas expõem metadados normais de conexão.

## Uso responsável

**O VEXOR não apoia, incentiva, facilita ou promove pirataria.** Não desenvolve, contribui com ou distribui ports, arquivos de jogos, versões vazadas, cracks, chaves ou mecanismos de contorno de DRM. Use apenas software que tenha autorização legal para utilizar e respeite licenças, termos e direitos autorais. O VEXOR não possui afiliação com editoras, lojas, projetos de runtime ou PortWatch. Não publique conteúdo ou links não autorizados nas issues.

## Desenvolvimento

Compile no Windows com SDK .NET 10:

    dotnet build Vexor.csproj -c Release
    dotnet run --project Tests/Tests.csproj
    dotnet publish Vexor.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true

Use --clean-preview para testar perfil vazio isolado. Install-Vexor.ps1 é destinado a desenvolvedores. Avisos de licença Microsoft estão em Licenses e incorporados no instalador. Esta é uma prévia: releases assinadas, tradução integral, descoberta mais ampla e perfis com múltiplos runtimes independentes continuam pendentes. Ainda não há licença separada de redistribuição do código-fonte.
