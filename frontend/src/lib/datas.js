// Datas "só o dia" no formato AAAA-MM-DD, sempre no fuso do aparelho.
//
// Não use new Date().toISOString() para isso: ele converte para UTC e, no
// Brasil, depois das 21h já devolve o dia seguinte.

export function paraIsoLocal(data) {
  const ano = data.getFullYear();
  const mes = String(data.getMonth() + 1).padStart(2, '0');
  const dia = String(data.getDate()).padStart(2, '0');
  return `${ano}-${mes}-${dia}`;
}

export function hojeIso() {
  return paraIsoLocal(new Date());
}
