# Arquitetura

**Justificativa:** Clean Architecture + CQRS + Ports and Adapters.

## 1. Clean Architecture

- Dependências apontam para dentro: camadas internas não dependem de camadas
  externas.
- Domínio e casos de uso (Application) não dependem de implementações de
  infraestrutura, facilitando a troca de tecnologias e os testes.
- Regras de negócio isoladas em Domain e Application.
- Testes de casos de uso e domínio sem banco ou HTTP; a infraestrutura pode ser
  substituída por fakes.
- Fronteiras claras entre camadas reduzem o acoplamento e facilitam a manutenção.
- Atende aos critérios do desafio: repositories, services, controllers,
  interfaces e dependency injection.

## 2. CQRS

- Consultas podem usar projeções, enquanto operações de escrita continuam usando
  transações via EF.
- Cada handler representa um caso de uso com responsabilidade única, facilitando
  manutenção e testes.
- Leitura e escrita podem evoluir separadamente.

## 3. Ports and Adapters

- Isola o domínio de frameworks externos.
- Facilita a substituição de tecnologias e dá flexibilidade na entrada e saída de
  dados.
