import '@fontsource-variable/archivo/wdth.css';
import './estilos.css';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter } from 'react-router';
import { App } from './App';
import { ErrorApi } from './api';

const consultas = new QueryClient({
  defaultOptions: {
    queries: {
      // Un rechazo de la API no se arregla repitiendo; un corte de conexión, quizá sí.
      retry: (veces, error) => veces < 2 && !(error instanceof ErrorApi && error.codigo >= 400 && error.codigo < 500),
      staleTime: 10_000,
    },
  },
});

createRoot(document.getElementById('raiz')!).render(
  <StrictMode>
    <QueryClientProvider client={consultas}>
      <BrowserRouter>
        <App />
      </BrowserRouter>
    </QueryClientProvider>
  </StrictMode>,
);
