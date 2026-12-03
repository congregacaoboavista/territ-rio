export default function Carregando({ texto = 'Carregando...' }) {
  return (
    <div className="flex flex-1 items-center justify-center p-8 text-gray-500" role="status">
      {texto}
    </div>
  );
}
