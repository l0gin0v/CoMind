import { Link, useNavigate } from 'react-router-dom';
import { useState } from 'react';
import { useAuth } from './api-authorization/AuthContext';
import { ThemeToggle } from './ThemeToggle';

function AuthLinks() {
    const { isAuthenticated, logout } = useAuth();
    const navigate = useNavigate();
    const [isLoggingOut, setIsLoggingOut] = useState(false);
    const [error, setError] = useState('');

    const handleLogout = async () => {
        if (isLoggingOut) return;

        setIsLoggingOut(true);
        setError('');

        try {
            await logout();
            navigate('/login');
        } catch {
            setError('Не удалось выйти из аккаунта.');
        } finally {
            setIsLoggingOut(false);
        }
    };

    if (isAuthenticated) {
        return (
            <li>
                <button
                    type="button"
                    onClick={handleLogout}
                    disabled={isLoggingOut}
                >
                    {isLoggingOut ? 'Выход...' : 'Выйти'}
                </button>
                {error && <span className="error" role="alert">{error}</span>}
            </li>
        );
    }

    return (
        <>
            <li><Link to="/login">Войти</Link></li>
            <li><Link to="/register">Регистрация</Link></li>
        </>
    );
}

export function NavMenu() {
    return (
        <header>
            <nav>
                <ul>
                    <li><Link to="/">CoMind</Link></li>
                </ul>

                <ul>
                    <li><Link to="/">Главная</Link></li>
                </ul>

                <ul>
                    <AuthLinks />
                    <li aria-hidden="true" className="nav-separator" />
                    <li><ThemeToggle /></li>
                </ul>
            </nav>
        </header>
    );
}