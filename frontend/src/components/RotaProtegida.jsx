import { Navigate, useLocation } from 'react-router';
import { useSessao } from '@/contexts/sessao';
import Carregando from './Carregando';

// Esconde a tela de quem não está logado (ou não é admin, quando pedido).
// É só conforto visual: quem protege os dados de verdade é a API, que confere
// o login e o papel em toda operação.
export default function RotaProtegida({ children, somenteAdmin = false }) {
  const { usuario, carregando } = useSessao();
  const local = useLocation();

  if (carregando) return <Carregando />;
  if (!usuario) return <Navigate to="/login" replace state={{ voltarPara: local.pathname }} />;
  if (somenteAdmin && usuario.tipo !== 'admin') return <Navigate to="/admin" replace />;
  return children;
}
