import { useState } from 'react';
import { useNavigate, Link } from 'react-router-dom';
import { useAuth } from './AuthContext';

const MIN_PASSWORD_LENGTH = 6;

function validateEmail(value) {
    return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value);
}

function getServerError(error) {
    let payload = error?.result;

    if (!payload && typeof error?.response === 'string') {
        try {
            payload = JSON.parse(error.response);
        } catch {
            // Ответ сервера не является JSON.
        }
    }

    const messages = Object.values(payload?.errors ?? {}).flat();

    if (messages.length > 0) {
        return messages.join(' ');
    }

    return payload?.detail
        ?? payload?.title
        ?? 'Registration failed. Please try again.';
}

export function RegisterPage() {
    const [email, setEmail] = useState('');
    const [password, setPassword] = useState('');
    const [emailTouched, setEmailTouched] = useState(false);
    const [passwordTouched, setPasswordTouched] = useState(false);
    const [error, setError] = useState('');
    const [isSubmitting, setIsSubmitting] = useState(false);

    const { register } = useAuth();
    const navigate = useNavigate();

    const emailValid = validateEmail(email);
    const passwordValid =
        password.length >= MIN_PASSWORD_LENGTH &&
        /[A-Z]/.test(password) &&
        /\d/.test(password) &&
        /[^a-zA-Z0-9]/.test(password);

    const handleSubmit = async (e) => {
        e.preventDefault();
        setError('');
        setEmailTouched(true);
        setPasswordTouched(true);

        if (!emailValid || !passwordValid || isSubmitting) return;

        setIsSubmitting(true);

        try {
            await register(email, password);
            navigate('/login');
        } catch (error) {
            setError(getServerError(error));
        } finally {
            setIsSubmitting(false);
        }
    };

    return (
        <article>
            <h2>Register</h2>

            {error && <p className="error" role="alert">{error}</p>}

            <form onSubmit={handleSubmit}>
                <label htmlFor="email">Email</label>
                <input
                    type="email"
                    id="email"
                    autoComplete="username"
                    value={email}
                    onChange={e => setEmail(e.target.value)}
                    onBlur={() => setEmailTouched(true)}
                    aria-invalid={emailTouched && !emailValid}
                    required
                />

                {emailTouched && !emailValid && (
                    <small>Please enter a valid email address.</small>
                )}

                <label htmlFor="password">Password</label>
                <input
                    type="password"
                    id="password"
                    autoComplete="new-password"
                    value={password}
                    onChange={e => setPassword(e.target.value)}
                    onBlur={() => setPasswordTouched(true)}
                    aria-invalid={passwordTouched && !passwordValid}
                    aria-describedby="password-helper"
                    required
                />

                <small id="password-helper">
                    Password must contain:
                    <br />
                    • At least 6 characters
                    <br />
                    • At least one uppercase letter
                    <br />
                    • At least one digit
                    <br />
                    • At least one special character
                </small>

                <button type="submit" disabled={isSubmitting}>
                    {isSubmitting ? 'Registering...' : 'Register'}
                </button>

                <p style={{ marginTop: '1rem' }}>
                    Already have an account? <Link to="/login">Log in</Link>
                </p>
            </form>
        </article>
    );
}