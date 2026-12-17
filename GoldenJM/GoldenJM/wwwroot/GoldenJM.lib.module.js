// "Inicializador JS" do Blazor: o blazor.web.js carrega este arquivo sozinho
// (pelo nome <Projeto>.lib.module.js) em todas as páginas.
import { iniciar } from "./js/site-publico.js";

export function afterWebStarted(blazor) {
  iniciar();                                        // primeira carga da página
  blazor.addEventListener("enhancedload", iniciar); // a cada navegação aprimorada
}
