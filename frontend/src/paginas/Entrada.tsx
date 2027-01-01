import { useMutation } from '@tanstack/react-query';
import type { FormEvent } from 'react';
import { Link } from 'react-router';
import { api, type Sesion } from '../api';

export function Entrada({ alEntrar }: { alEntrar: (sesion: Sesion) => void }) {
  const entrada = useMutation({
    mutationFn: (datos: FormData) => api.entrar(String(datos.get('cuenta')), String(datos.get('clave'))),
    onSuccess: alEntrar,
  });

  function enviar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    entrada.mutate(new FormData(evento.currentTarget));
  }

  return (
    <main className="entrada">
      <section className="entrada-ejemplo" aria-label="Ejemplo de una solicitud clasificada">
        <blockquote>El pedido de vasos tenía que llegar ayer y abrimos mañana a las ocho.</blockquote>
        <p className="entrada-frase">
          Es un <mark>retraso</mark> con urgencia <mark>alta</mark>. Va&nbsp;a&nbsp;<mark>logística</mark>.
        </p>
      </section>
      <form className="entrada-formulario" onSubmit={enviar}>
        <h1>Gestor de solicitudes</h1>
        <p>La IA propone. Tú decides.</p>
        <label>Usuario<input name="cuenta" autoComplete="username" autoCapitalize="none" required autoFocus /></label>
        <label>Contraseña<input name="clave" type="password" autoComplete="current-password" required /></label>
        {entrada.isError && <p className="error" role="alert">{entrada.error.message}</p>}
        <button className="boton" disabled={entrada.isPending}>{entrada.isPending ? 'Entrando…' : 'Entrar'}</button>
        <Link to="/">Volver al inicio</Link>
      </form>
    </main>
  );
}
