import { useState } from 'react'

/**
 * État d'un formulaire : valeurs, erreurs à afficher, gestion de l'envoi.
 * Une erreur n'apparaît qu'une fois le champ quitté, ou après un premier envoi.
 *
 *   const { values, bind, submit, setValue, reset } = useFormState({ initialValues, validate })
 *   <form onSubmit={submit(FIELD_IDS, (values) => ...)}>
 *     <Field id="email" label="E-mail" {...bind('email')} />
 */
export function useFormState({ initialValues, validate }) {
  const [values, setValues] = useState(initialValues)
  const [touched, setTouched] = useState({})
  const [submitted, setSubmitted] = useState(false)
  // Erreurs renvoyées par le serveur : par champ, ou générale. Effacées dès que l'utilisateur corrige.
  const [serverErrors, setServerErrors] = useState({})
  const [formError, setFormError] = useState(null)
  const [pending, setPending] = useState(false)

  const errors = validate(values)

  /** Props prêtes pour <Field /> : nom, valeur, changements, et erreur visible. */
  const bind = (name) => ({
    name,
    value: values[name],
    onChange: (e) => {
      setValues((prev) => ({ ...prev, [name]: e.target.value }))
      setServerErrors((prev) => ({ ...prev, [name]: undefined }))
      setFormError(null)
    },
    onBlur: () => setTouched((prev) => ({ ...prev, [name]: true })),
    error: (submitted || touched[name] ? errors[name] : undefined) ?? serverErrors[name],
  })

  /** Change une valeur qui n'est pas un champ texte (une image, un choix…). */
  const setValue = (name, value) => {
    setValues((prev) => ({ ...prev, [name]: value }))
    setServerErrors((prev) => ({ ...prev, [name]: undefined }))
    setFormError(null)
  }

  /** Remet le formulaire à zéro (et masque les erreurs). */
  const reset = (nextValues = initialValues) => {
    setValues(nextValues)
    setTouched({})
    setSubmitted(false)
    setServerErrors({})
    setFormError(null)
  }

  /**
   * Affiche une erreur de l'API : chaque message qui vise un champ du formulaire va sous ce champ
   * (« Pseudo » → pseudo), les autres deviennent l'erreur générale.
   */
  const showServerError = (error) => {
    const byField = {}
    const general = []
    for (const [key, messages] of Object.entries(error.fieldErrors ?? {})) {
      const field = key.charAt(0).toLowerCase() + key.slice(1)
      if (field in values) byField[field] = messages[0]
      else general.push(messages[0])
    }
    setServerErrors(byField)
    setFormError(general[0] ?? (Object.keys(byField).length === 0 ? error.message : null))
  }

  /**
   * Fabrique le gestionnaire de <form onSubmit>.
   * `fieldIds` : { champ: id } dans l'ordre de la page, pour mettre le focus sur le premier champ en erreur.
   * `onValid(values)` n'est appelé que si tout est valide. S'il renvoie une promesse, `pending` reste vrai
   * jusqu'à sa fin, et une erreur de l'API est affichée sous les champs concernés.
   */
  const submit = (fieldIds, onValid) => async (event) => {
    event.preventDefault()
    if (pending) return
    setSubmitted(true)

    const firstInvalid = Object.keys(fieldIds).find((field) => errors[field])
    if (firstInvalid) {
      document.getElementById(fieldIds[firstInvalid])?.focus()
      return
    }

    setPending(true)
    setFormError(null)
    try {
      await onValid(values)
    } catch (error) {
      showServerError(error)
    } finally {
      setPending(false)
    }
  }

  return { values, bind, submit, setValue, reset, pending, formError }
}