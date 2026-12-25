import React from 'react'; import ReactDOM from 'react-dom/client'; import App from './app/App'; import AuthGate from './app/AuthGate'; import './styles/global.css'; import { registerServiceWorker } from './registerServiceWorker'; registerServiceWorker();
ReactDOM.createRoot(document.getElementById('root')!).render(<React.StrictMode><AuthGate><App /></AuthGate></React.StrictMode>);
