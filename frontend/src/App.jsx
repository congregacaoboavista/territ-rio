import { lazy, Suspense } from 'react';
import { Link, Route, Routes } from 'react-router';
import Carregando from './components/Carregando';
import RotaProtegida from './components/RotaProtegida';
import Inicio from './pages/Inicio';
import Territorio from './pages/Territorio';
import Quadra from './pages/Quadra';

// As telas do painel só são baixadas por quem entra nelas: quem abre o link
// de uma quadra no celular carrega menos coisa.
const Login = lazy(() => import('./pages/Login'));
const Painel = lazy(() => import('./pages/admin/Painel'));
const Cadastro = lazy(() => import('./pages/admin/Cadastro'));

// Os endereços são os mesmos do site antigo: links já enviados no WhatsApp continuam valendo.
export default function App() {
  return (
    <Suspense fallback={<Carregando />}>
      <Routes>
        <Route path="/" element={<Inicio />} />
        <Route path="/territorio/:id" element={<Territorio />} />
        <Route path="/quadra/:id" element={<Quadra />} />
        <Route path="/login" element={<Login />} />
        <Route
          path="/admin"
          element={
            <RotaProtegida>
              <Painel />
            </RotaProtegida>
          }
        />
        <Route
          path="/admin/cadastro"
          element={
            <RotaProtegida somenteAdmin>
              <Cadastro />
            </RotaProtegida>
          }
        />
        <Route path="*" element={<NaoEncontrada />} />
      </Routes>
    </Suspense>
  );
}

function NaoEncontrada() {
  return (
    <main className="flex flex-1 flex-col items-center justify-center gap-4 p-8 text-center">
      <h1 className="text-2xl font-bold">Página não encontrada</h1>
      <Link to="/" className="text-blue-600 underline">
        Voltar para o início
      </Link>
    </main>
  );
}
