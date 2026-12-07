# VEXOR — Universal Runtime Manager

[English](README.md) | Português (Brasil)

O VEXOR é um lançador de jogos personalizado e gerenciador de runtimes independente para Windows. Seu objetivo é organizar jogos e aplicativos locais, apresentar recomendações informativas adaptadas ao hardware e simplificar a execução e o acompanhamento de sessões. Não é um port de jogo, emulador, distribuidor de jogos ou projeto de desenvolvimento de camadas de compatibilidade.

## Funcionalidades

- Interface Crystal monocromática; execução local direta ou pelo adaptador opcional existente.
- Visão do hardware e histórico de desempenho local quando há telemetria disponível.
- Recomendações comunitárias a partir do [PortWatch VI](https://github.com/4lwayz/portwatch-vi) e Lab. Consulta ao abrir a seção Runtimes e a cada cinco minutos enquanto ela estiver visível; a frequência de publicação da fonte varia.
- Ordenação heurística por pontuação Lab, relatos da marca da GPU, tamanho da amostra, taxa reportada de funcionamento e pressão de RAM/VRAM observada. Não são benchmarks do seu modelo exato de CPU/GPU, requisitos mínimos, auditorias de segurança ou garantias de compatibilidade.
- Filtragem de registros conhecidos como removidos, sinalizados, arquivados ou sujeitos a retirada; verificação de disponibilidade pública de repositórios candidatos. Durante limites da API GitHub, as estatísticas comunitárias permanecem visíveis, mas links não verificados ficam indisponíveis. Disponibilidade não comprova segurança ou regularidade jurídica.
- Navegação, telas principais e catálogo em português brasileiro e inglês; algumas mensagens antigas de diagnóstico ainda não estão traduzidas.
- Dados em %LOCALAPPDATA%\Vexor. O VEXOR não envia logs de sessão ou telemetria de hardware. As consultas públicas ao GitHub expõem metadados de rede normais ao serviço.

## Compilar e instalar

Requisitos: Windows 10/11, SDK .NET 10 para compilar e .NET 10 Desktop Runtime para executar builds dependentes do framework.

Na pasta do projeto:

    dotnet build Vexor.csproj -c Release
    dotnet run --project Tests/Tests.csproj
    powershell -NoProfile -File .\Install-Vexor.ps1

O script instala a aplicação na pasta Programs do usuário e cria um atalho no menu Iniciar, sem solicitar privilégios administrativos. Para fixar, localize VEXOR no Iniciar e selecione Fixar em Iniciar. Para trocar o idioma, use Preferências e reabra a aplicação.

Na primeira execução, abra Biblioteca e use o ícone + para selecionar um ou mais executáveis de jogos instalados que você tenha autorização para utilizar. Selecione um jogo e pressione Jogar (ou dê dois cliques). A biblioteca é persistida localmente; remover uma entrada não exclui o jogo. Não é necessário baixar jogos nem instalar runtimes. Configurações opcionais de runtime existentes aparecem como entradas separadas. Configure-as em Preferências apenas se necessário. Use --clean-preview para inspecionar um perfil vazio e isolado de primeira execução. O adaptador existente é opcional; os itens do catálogo são informativos e não baixam, instalam ou executam automaticamente binários de terceiros. Outros adaptadores ainda não foram implementados.

## Uso responsável e política antipirataria

**O VEXOR não apoia, incentiva, facilita ou promove pirataria.** Não desenvolvemos, contribuímos com ou distribuímos nenhum port de jogo. Não disponibilizamos arquivos de jogos, versões vazadas, cracks, chaves, mecanismos de contorno de DRM ou links para cópias não autorizadas. Os usuários devem obter software legalmente e respeitar licenças, termos de serviço e direitos autorais. O VEXOR não possui afiliação com editoras de jogos, plataformas, projetos de runtime ou o PortWatch. Marcas e softwares de terceiros pertencem aos seus titulares. Os dados públicos comunitários são utilizados apenas como metadados informativos; a presença de um projeto não representa endosso.

Não envie conteúdo protegido, chaves, downloads não autorizados ou pedidos de contorno de proteções em issues ou pull requests. Relate problemas de segurança de forma privada quando possível.

## Estado do desenvolvimento

A versão 0.5.0 é uma prévia de desenvolvimento. Publicação do código não equivale a lançamento de instalador assinado. Instalação e rollback de runtimes precisam de testes isolados. Outros adaptadores, tradução completa, armazenamento em unidades separadas, releases assinadas e compatibilidade mais específica de hardware estão em desenvolvimento. A visibilidade pública não concede licença de redistribuição; ainda não foi definida uma licença.
