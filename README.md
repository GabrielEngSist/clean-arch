# clean-arch

## N-Tier

Estrutura em camadas: 

```mermaid
graph TD
    
    Client["User/Client"] --> Presentation
    Presentation --> Client
    
    subgraph Solution
        Presentation --> BL["Business Logic"]
        BL["Business Logic"] --> DA["Data Access"]
    end

    DA --> Database
```

- Acoplamento Alto
- Simples

## Horas de experiência profissional (.NET 10)

Novo projeto em [`horas-experiencia/`](horas-experiencia/README.md): calculadora de horas de experiência com calendário real (dias úteis, feriados nacionais/estaduais/municipais, férias e produtividade). Não usa médias anuais e não inventa variáveis omitidas.

## Clean Architechture

```mermaid
graph TD
    Database
    Client["User/Client"] --> Presentation
    subgraph Solution
        Presentation --> Application
        Infrastructure --> Application
        Application --> Domain
    end
    Infrastructure --> Database
```

- Camada de dominio não depende das demais
- regras de negócio isoladas
- Complexidade alta
- Baixo acoplamento