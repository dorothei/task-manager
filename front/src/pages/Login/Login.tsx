import { FormEvent, useState } from "react"
import { useLocation, useNavigate } from "react-router-dom"
import { AuthStep } from "./types/authstep"
import { CURRENT_EMAIL_KEY } from "../../constans/email_key"
import { AUTH_KEY } from "../../constans/auth_key"
import { api } from "../../api/api"
import { z } from "zod"

const emailSchema = z.string().trim().email('Введите корректный email.')

const loginSchema = z.object({
  email: emailSchema,
  password: z.string().min(6, 'Пароль должен содержать минимум 6 символов.'),
})

const registrationSchema = z.object({
  email: emailSchema,
  nickname: z.string().trim().min(1, 'Введите никнейм.'),
  password: z.string().min(6, 'Пароль должен содержать минимум 6 символов.'),
  confirmation: z.string(),
}).refine((values) => values.password === values.confirmation, {
  message: 'Пароли не совпадают.',
  path: ['confirmation'],
})

type FieldErrors = Record<string, string>

const getFieldErrors = (issues: z.ZodIssue[]): FieldErrors => issues.reduce<FieldErrors>((errors, issue) => {
  const field = issue.path[0]

  if (typeof field === 'string' && !errors[field]) {
    errors[field] = issue.message
  }

  return errors
}, {})

export function LoginPage() {
  const navigate = useNavigate()
  const location = useLocation()
  const [step, setStep] = useState<AuthStep>('email')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [nickname, setNickname] = useState('')
  const [confirmation, setConfirmation] = useState('')
  const [remember, setRemember] = useState(true)
  const [error, setError] = useState('')
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({})
  const [notice, setNotice] = useState('')

  const completeAuth = (authenticatedEmail: string, token: string) => {
    window.localStorage.setItem(CURRENT_EMAIL_KEY, authenticatedEmail)

    if (remember) {
      window.localStorage.setItem(AUTH_KEY, token)
      window.sessionStorage.removeItem(AUTH_KEY)
    } else {
      window.localStorage.removeItem(AUTH_KEY)
      window.sessionStorage.setItem(AUTH_KEY, token)
    }

    const destination = (location.state as { from?: string } | null)?.from ?? '/workspaces'
    navigate(destination, { replace: true })
  }

  const handleEmailSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const emailResult = emailSchema.safeParse(email)

    if (!emailResult.success) {
      setFieldErrors(getFieldErrors(emailResult.error.issues))
      setError('')
      setError('Введите корректный email.')
      return
    }

    const normalizedEmail = emailResult.data.toLowerCase()
    setEmail(normalizedEmail)
    setFieldErrors({})
    setError('')
    setNotice('')

    setStep('password')
  }

  const handlePasswordSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const loginResult = loginSchema.safeParse({ email, password })

    if (!loginResult.success) {
      setFieldErrors(getFieldErrors(loginResult.error.issues))
      setError('')
      return
    }

    try {
      const user = await api.login(loginResult.data.email, loginResult.data.password)
      completeAuth(user.email, user.accessToken)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Не удалось войти.')
    }
  }

  const handleRegisterSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const registrationResult = registrationSchema.safeParse({ email, nickname, password, confirmation })

    if (!registrationResult.success) {
      setFieldErrors(getFieldErrors(registrationResult.error.issues))
      setError('')
      return
    }

    try {
      const user = await api.register(registrationResult.data.email, registrationResult.data.nickname, registrationResult.data.password)
      completeAuth(user.email, user.accessToken)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Не удалось зарегистрироваться.')
    }
  }

  const resetToEmail = () => {
    setStep('email')
    setError('')
    setFieldErrors({})
    setNotice('')
    setPassword('')
    setConfirmation('')
  }

  return (
    <main className="auth-page">
      <section className="auth-card" aria-label="Авторизация Owlmighty">
        <div className="product-name auth-product-name">Owlmighty</div>

        {step === 'email' && (
          <div className="auth-step" key="email">
            <div className="step-heading">
              <h1>Какой у вас email?</h1>
              <p>Введите email, чтобы продолжить.</p>
            </div>
            <form className="auth-form" onSubmit={handleEmailSubmit} noValidate>
              <label className="field">
                <span className="sr-only">Email</span>
                <input
                  type="email"
                  value={email}
                  onChange={(event) => setEmail(event.target.value)}
                  placeholder="Введите email..."
                  autoComplete="email"
                  autoFocus
                />
              </label>
              {fieldErrors.email && <p className="form-error" role="alert">{fieldErrors.email}</p>}
              {error && <p className="form-error" role="alert">{error}</p>}
              <button className="action-button" type="submit">Продолжить с email</button>
            </form>
            <p className="back-link">Уже есть аккаунт? Введите свой email выше.</p>
          </div>
        )}

        {step === 'password' && (
          <div className="auth-step" key="password">
            <div className="step-heading">
              <h1>Введите пароль</h1>
              <p>{email}</p>
            </div>
            {notice && <p className="form-notice" role="status">{notice}</p>}
            <form className="auth-form" onSubmit={handlePasswordSubmit} noValidate>
              <label className="field">
                <span className="sr-only">Пароль</span>
                <input
                  type="password"
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                  placeholder="Введите пароль..."
                  autoComplete="current-password"
                  autoFocus
                />
              </label>
              {fieldErrors.password && <p className="form-error" role="alert">{fieldErrors.password}</p>}
              <label className="checkbox-label">
                <input
                  type="checkbox"
                  checked={remember}
                  onChange={(event) => setRemember(event.target.checked)}
                />
                <span>Запомнить меня</span>
              </label>
              {error && <p className="form-error" role="alert">{error}</p>}
              <button className="action-button" type="submit">Войти</button>
            </form>
            <button className="back-link back-button" type="button" onClick={() => setStep('register')}>
              Создать аккаунт
            </button>
            <button className="back-link back-button secondary-back" type="button" onClick={resetToEmail}>
              Назад
            </button>
          </div>
        )}

        {step === 'register' && (
          <div className="auth-step" key="register">
            <div className="step-heading">
              <h1>Создайте аккаунт</h1>
              <p>Введите данные для регистрации.</p>
            </div>
            <form className="auth-form" onSubmit={handleRegisterSubmit} noValidate>
              <label className="field">
                <span className="sr-only">Никнейм</span>
                <input
                  type="text"
                  value={nickname}
                  onChange={(event) => setNickname(event.target.value)}
                  placeholder="Никнейм..."
                  autoComplete="nickname"
                  autoFocus
                />
              </label>
              {fieldErrors.nickname && <p className="form-error" role="alert">{fieldErrors.nickname}</p>}
              <label className="field">
                <span className="sr-only">Пароль</span>
                <input
                  type="password"
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                  placeholder="Пароль..."
                  autoComplete="new-password"
                />
              </label>
              {fieldErrors.password && <p className="form-error" role="alert">{fieldErrors.password}</p>}
              <label className="field">
                <span className="sr-only">Подтверждение пароля</span>
                <input
                  type="password"
                  value={confirmation}
                  onChange={(event) => setConfirmation(event.target.value)}
                  placeholder="Подтверждение пароля..."
                  autoComplete="new-password"
                />
              </label>
              {fieldErrors.confirmation && <p className="form-error" role="alert">{fieldErrors.confirmation}</p>}
              {error && <p className="form-error" role="alert">{error}</p>}
              <button className="action-button" type="submit">Зарегистрироваться</button>
            </form>
            <button className="back-link back-button" type="button" onClick={resetToEmail}>Назад</button>
          </div>
        )}


      </section>
    </main>
  )
}
