const form = document.getElementById("formulario");
const resultado = document.getElementById("resultado");
const erro = document.getElementById("erro");

document.getElementById("exemplo").addEventListener("click", () => {
  form.dataInicial.value = "2020-01-15";
  form.dataFinal.value = "2024-12-31";
  form.local.value = "São Paulo, SP, Brasil";
  form.horasDiarias.value = "8";
  form.diasDaSemana.value = "seg, ter, qua, qui, sex";
  form.horasExtras.value = "2";
  form.periodicidadeHorasExtras.value = "semana";
  form.percentualProdutivo.value = "70";
  form.percentualAtividadePrincipal.value = "80";
  form.diasDeFeriasPorAno.value = "30";
  form.incluirPontosFacultativos.checked = true;
  form.periodosDeFerias.value = "";
  form.afastamentos.value = "";
  form.feriadosAdicionais.value = "";
  form.rankingN.value = "10";
  form.rankingP.value = "2";
  form.xpPorHora.value = "100";
});

form.addEventListener("submit", async (event) => {
  event.preventDefault();
  erro.hidden = true;
  resultado.hidden = true;

  const corpo = montarPayload();

  try {
    const resposta = await fetch("/api/calcular", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(corpo)
    });

    const dados = await resposta.json();
    if (!resposta.ok) {
      throw new Error(dados.erro || "Não foi possível calcular.");
    }

    resultado.innerHTML = render(dados);
    resultado.hidden = false;
    resultado.scrollIntoView({ behavior: "smooth", block: "start" });
  } catch (ex) {
    erro.textContent = ex.message;
    erro.hidden = false;
  }
});

function montarPayload() {
  const vazioParaNulo = (valor) => (valor === "" ? null : valor);
  const numero = (valor) => (valor === "" ? null : Number(valor));

  return {
    dataInicial: form.dataInicial.value,
    dataFinal: form.dataFinal.value,
    local: vazioParaNulo(form.local.value),
    horasDiarias: numero(form.horasDiarias.value),
    diasDaSemana: vazioParaNulo(form.diasDaSemana.value),
    percentualProdutivo: numero(form.percentualProdutivo.value),
    percentualAtividadePrincipal: numero(form.percentualAtividadePrincipal.value),
    horasExtras: numero(form.horasExtras.value),
    periodicidadeHorasExtras: vazioParaNulo(form.periodicidadeHorasExtras.value),
    diasDeFeriasPorAno: numero(form.diasDeFeriasPorAno.value),
    incluirPontosFacultativos: form.incluirPontosFacultativos.checked,
    periodosDeFerias: parsePeriodos(form.periodosDeFerias.value),
    afastamentos: parsePeriodos(form.afastamentos.value),
    feriadosAdicionais: parseFeriados(form.feriadosAdicionais.value),
    rankingN: numero(form.rankingN.value),
    rankingP: numero(form.rankingP.value),
    xpPorHora: numero(form.xpPorHora.value)
  };
}

function parsePeriodos(texto) {
  return texto
    .split(/\n|;/)
    .map((linha) => linha.trim())
    .filter(Boolean)
    .map((linha) => {
      const [inicio, fim, motivo] = linha.split(":").map((x) => x.trim());
      return { inicio, fim, motivo: motivo || null };
    });
}

function parseFeriados(texto) {
  return texto
    .split(/\n|;/)
    .map((linha) => linha.trim())
    .filter(Boolean)
    .map((linha) => {
      const [data, ...resto] = linha.split(":");
      return { data: data.trim(), nome: resto.join(":").trim() || "Feriado informado" };
    });
}

function fmt(valor) {
  if (valor === null || valor === undefined) {
    return "não calculado";
  }
  return Number(valor).toLocaleString("pt-BR", { minimumFractionDigits: 2, maximumFractionDigits: 4 });
}

function render(dados) {
  const totais = [
    ["Dias úteis possíveis", dados.totais.totalDiasUteisPossiveis],
    ["Dias efetivamente trabalhados", dados.totais.totalDiasEfetivamenteTrabalhados],
    ["Horas normais", fmt(dados.totais.totalHorasNormais)],
    ["Horas extras", fmt(dados.totais.totalHorasExtras)],
    ["Horas brutas", fmt(dados.totais.totalHorasBrutas)],
    ["Horas produtivas", fmt(dados.totais.totalHorasProdutivas)],
    ["Horas da atividade principal", fmt(dados.totais.totalHorasAtividadePrincipal)]
  ];

  const ausentes = (dados.variaveisAusentes || [])
    .map((v) => `<li class="aviso"><strong>${esc(v.nome)}</strong><div>${esc(v.descricao)}</div>${v.formulaParametrizada ? `<div class="hint">${esc(v.formulaParametrizada)}</div>` : ""}</li>`)
    .join("");

  const avisos = (dados.avisos || []).map((a) => `<li class="aviso">${esc(a)}</li>`).join("");

  const etapas = (dados.etapas || [])
    .map((e) => `
      <li>
        <div><span class="num">${e.numero}.</span><strong>${esc(e.titulo)}</strong> — <span class="valor">${fmt(e.valor)} ${esc(e.unidade || "")}</span></div>
        <p>${esc(e.descricao)}</p>
        <ul>${(e.detalhes || []).map((d) => `<li>${esc(d)}</li>`).join("")}</ul>
      </li>`)
    .join("");

  const feriados = (dados.feriados || [])
    .filter((f) => f.caiuEmDiaUtil)
    .map((f) => `<li class="feriado">${esc(f.data)} — ${esc(f.nome)} (${esc(f.abrangencia)}${f.facultativo ? ", facultativo" : ""})</li>`)
    .join("");

  const ranking = dados.ranking
    ? `
      <div class="titulo-rank">
        <span>Título</span>
        <strong>${esc(dados.ranking.titulo)}</strong>
        <p>${fmt(dados.ranking.progressoNoRanking)}% neste ranking · ${fmt(dados.ranking.progressoAteImortal)}% até Imortal</p>
        <p>Próximo: ${esc(dados.ranking.proximoTitulo || "Nenhum")} · faltam ${fmt(dados.ranking.horasRestantes)} h (${fmt(dados.ranking.xpRestante)} XP)</p>
        ${dados.ranking.eImortal ? `<p>XP excedente: ${fmt(dados.ranking.xpExcedente)}</p>` : ""}
        <p class="hint">Horas jogadas: ${fmt(dados.ranking.horasJogadas || dados.ranking.horas)} (${esc(dados.ranking.horasUtilizadasDe)}) · XP total: ${fmt(dados.ranking.xpTotal)} · Hmax: ${fmt(dados.ranking.hmax)}</p>
      </div>
      <div class="totais">
        <div class="total"><span>XP atual do ranking</span><strong>${fmt(dados.ranking.xpAtualDoRanking)}</strong></div>
        <div class="total"><span>XP do próximo ranking</span><strong>${fmt(dados.ranking.xpProximoRanking)}</strong></div>
        <div class="total"><span>XP restante</span><strong>${fmt(dados.ranking.xpRestante)}</strong></div>
        <div class="total"><span>Horas restantes</span><strong>${fmt(dados.ranking.horasRestantes)}</strong></div>
      </div>
      ${dados.ranking.tabela ? `
        <h2>Tabela de limites</h2>
        <table class="limites">
          <thead><tr><th>Ranking</th><th>Índice</th><th>Horas mínimas</th><th>XP mínimo</th></tr></thead>
          <tbody>
            ${dados.ranking.tabela.map((l) => `<tr class="${l.indice === dados.ranking.indice ? "atual" : ""}"><td>${esc(l.ranking || l.titulo)}</td><td>${l.indice}</td><td>${fmt(l.horasMinimas)}</td><td>${fmt(l.xpMinimo)}</td></tr>`).join("")}
          </tbody>
        </table>` : ""}`
    : "";

  return `
    ${ranking}
    <h2>Totais</h2>
    <div class="totais">
      ${totais.map(([rotulo, valor]) => `<div class="total"><span>${rotulo}</span><strong>${valor}</strong></div>`).join("")}
    </div>
    ${ausentes ? `<h2>Variáveis não informadas</h2><ul class="avisos">${ausentes}</ul>` : ""}
    ${avisos ? `<h2>Avisos</h2><ul class="avisos">${avisos}</ul>` : ""}
    <h2>Etapas</h2>
    <ol class="etapas">${etapas}</ol>
    ${feriados ? `<h2>Feriados em dia da jornada</h2><ul class="feriados">${feriados}</ul>` : ""}
    <h2>Relatório completo</h2>
    <pre class="relatorio">${esc(dados.relatorio || "")}</pre>
  `;
}

function esc(texto) {
  return String(texto ?? "")
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;");
}
