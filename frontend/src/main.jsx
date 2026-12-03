import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter } from 'react-router';
import App from './App';
import SessaoProvider from './contexts/SessaoProvider';
import { CONGREGACAO } from './config/congregacao';
import './index.css';

document.title = CONGREGACAO.tituloAba;

createRoot(document.getElementById('root')).render(
  <StrictMode>
    <BrowserRouter>
      <SessaoProvider>
        <App />
      </SessaoProvider>
    </BrowserRouter>
  </StrictMode>,
);
