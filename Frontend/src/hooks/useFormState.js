import { useState } from 'react'

/**
 * État d'un formulaire : valeurs, erreurs à afficher, gestion de l'envoi.
 * Une erreur n'apparaît qu'une fois le champ quitté, ou après un premier envoi.
 *
 *   const { values, bind, submit } = useFormState({ initialValues, validate })
 *   <form onSubmit={submit(FIELD_IDS, (values) => ...)}>
 *     <Field id="email" label="E-mail" {...bind('email')} />
 */
export function useFormState({ initialValues, validate }) {
  const [values, setValues] = useState(initialValues)
  const [touched, setTouched] = useState({})
  const [submitted, setSubmitted] = useState(false)

  const errors = validate(values)

  /** Props prêtes pour <Field /> : nom, valeur, changements, et erreur visible. */
  const bind = (name) => ({
    name,
    value: values[name],
    onChange: (e) => setValues((prev) => ({ ...prev, [name]: e.target.value })),
    onBlur: () => setTouched((prev) => ({ ...prev, [name]: true })),
    error: submitted || touched[name] ? errors[name] : undefined,
  })

  /**
   * Fabrique le gestionnaire de <form onSubmit>.
   * `fieldIds` : { champ: id } dans l'ordre de la page, pour mettre le focus sur le premier champ en erreur.
   * `onValid(values)` n'est appelé que si tout est valide.
   */
  const submit = (fieldIds, onValid) => (event) => {
    event.preventDefault()
    setSubmitted(true)

    const firstInvalid = Object.keys(fieldIds).find((field) => errors[field])
    if (firstInvalid) {
      document.getElementById(fieldIds[firstInvalid])?.focus()
      return
    }
    onValid(values)
  }

  return { values, bind, submit }
}
